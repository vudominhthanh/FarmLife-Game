package economy_service.repository;

import commonlib.contracts.InventorySlotDelta;
import economy_service.entity.enums.MailboxSourceType;
import lombok.RequiredArgsConstructor;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

@Repository
@RequiredArgsConstructor
public class InventoryNativeRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public record LockedSlot(UUID slotId, short slotIndex, int lockQty, int quantityAfterLock, int lockedQuantityAfter, short quality) {}

    public record PatternAResult(InventorySlotDelta slotDelta, boolean overflowToMailbox) {}

    public PatternAResult addItemPatternA(
            UUID playerId,
            UUID inventoryId,
            int capacity,
            String itemCode,
            int addQty,
            short quality,
            String reason,
            UUID refId,
            MailboxSourceType overflowSourceType
    ) {
        jdbc.getJdbcOperations().execute(
                "SELECT pg_advisory_xact_lock(hashtext('" + inventoryId + "'))"
        );

        Integer maxStackBoxed = jdbc.queryForObject(
                "SELECT CASE WHEN stackable THEN max_stack ELSE 1 END FROM economy.items_catalog WHERE item_code = :itemCode",
                new MapSqlParameterSource().addValue("itemCode", itemCode), Integer.class);
        int maxStack = maxStackBoxed == null || maxStackBoxed < 1 ? 999 : maxStackBoxed;

        int remaining = addQty;
        InventorySlotDelta lastDelta = null;

        while (remaining > 0) {
            List<Object[]> slots = jdbc.query("""
                    SELECT slot_id, slot_index, quantity, locked_quantity
                    FROM economy.inventory_items
                    WHERE inventory_id = :invId AND item_code = :itemCode AND quality = :quality
                      AND quantity < :maxStack
                    ORDER BY slot_index ASC
                    LIMIT 1
                    FOR UPDATE
                    """, new MapSqlParameterSource()
                            .addValue("invId", inventoryId)
                            .addValue("itemCode", itemCode)
                            .addValue("quality", quality)
                            .addValue("maxStack", maxStack),
                    (rs, rowNum) -> new Object[]{
                            UUID.fromString(rs.getString("slot_id")),
                            rs.getShort("slot_index"),
                            rs.getInt("quantity"),
                            rs.getInt("locked_quantity")});
            if (slots.isEmpty()) break;

            UUID slotId = (UUID) slots.get(0)[0];
            short slotIndex = (Short) slots.get(0)[1];
            int currentQty = (Integer) slots.get(0)[2];
            int lockedQty = (Integer) slots.get(0)[3];
            int add = Math.min(remaining, maxStack - currentQty);

            jdbc.update("""
                    UPDATE economy.inventory_items
                    SET quantity = quantity + :add, version = version + 1
                    WHERE slot_id = :slotId
                    """, new MapSqlParameterSource().addValue("add", add).addValue("slotId", slotId));
            insertItemTransaction(inventoryId, slotId, itemCode, add, reason, refId);
            lastDelta = new InventorySlotDelta(slotId, slotIndex, itemCode, add, currentQty + add, lockedQty, quality);
            remaining -= add;
        }

        while (remaining > 0) {
            List<Short> freeSlots = jdbc.query("""
                    SELECT gs.idx
                    FROM generate_series(0, :maxIdx) AS gs(idx)
                    LEFT JOIN economy.inventory_items i
                      ON i.inventory_id = :invId AND i.slot_index = gs.idx
                    WHERE i.slot_id IS NULL
                    ORDER BY gs.idx ASC
                    LIMIT 1
                    """, new MapSqlParameterSource()
                            .addValue("maxIdx", capacity - 1)
                            .addValue("invId", inventoryId),
                    (rs, rowNum) -> rs.getShort("idx"));
            if (freeSlots.isEmpty()) break;

            short freeIdx = freeSlots.get(0);
            int add = Math.min(remaining, maxStack);
            UUID newSlotId = UUID.randomUUID();
            jdbc.update("""
                    INSERT INTO economy.inventory_items
                        (slot_id, inventory_id, slot_index, item_code, quantity, locked_quantity, quality, instance_data, version)
                    VALUES
                        (:slotId, :invId, :slotIndex, :itemCode, :qty, 0, :quality, '{}'::jsonb, 0)
                    """, new MapSqlParameterSource()
                    .addValue("slotId", newSlotId)
                    .addValue("invId", inventoryId)
                    .addValue("slotIndex", freeIdx)
                    .addValue("itemCode", itemCode)
                    .addValue("qty", add)
                    .addValue("quality", quality));
            insertItemTransaction(inventoryId, newSlotId, itemCode, add, reason, refId);
            lastDelta = new InventorySlotDelta(newSlotId, freeIdx, itemCode, add, add, 0, quality);
            remaining -= add;
        }

        if (remaining > 0) {
            jdbc.update("""
                    INSERT INTO economy.mailbox_items
                        (mail_item_id, player_id, item_code, quantity, quality, source_type, ref_id)
                    VALUES
                        (:mailId, :playerId, :itemCode, :qty, :quality, :sourceType, :refId)
                    """, new MapSqlParameterSource()
                    .addValue("mailId", UUID.randomUUID())
                    .addValue("playerId", playerId)
                    .addValue("itemCode", itemCode)
                    .addValue("qty", remaining)
                    .addValue("quality", quality)
                    .addValue("sourceType", overflowSourceType.name())
                    .addValue("refId", refId));
            return new PatternAResult(lastDelta, true);
        }

        return new PatternAResult(lastDelta, false);
    }

    public List<LockedSlot> lockItemsPatternB(
            UUID inventoryId,
            String itemCode,
            short quality,
            int needed
    ) {
        String patternBSql = """
                WITH available AS (
                      SELECT slot_id, slot_index, quality, quantity - locked_quantity AS avail
                      FROM economy.inventory_items
                      WHERE inventory_id = :invId
                      AND item_code = :itemCode
                      AND (:quality < 0 OR quality = :quality)
                      AND quantity - locked_quantity > 0
                    ORDER BY slot_index ASC
                    FOR UPDATE
                ),
                running AS (
                    SELECT slot_id, avail,
                           SUM(avail) OVER (
                               ORDER BY slot_index ASC
                               ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
                           ) AS cum,
                           SUM(avail) OVER () AS total_available
                    FROM available
                ),
                to_lock AS (
                    SELECT slot_id,
                           LEAST(avail, GREATEST(0, :needed - (cum - avail))) AS lock_qty
                    FROM running
                    WHERE total_available >= :needed
                      AND cum - avail < :needed
                )
                UPDATE economy.inventory_items i
                SET locked_quantity = i.locked_quantity + t.lock_qty,
                    version         = i.version + 1
                FROM to_lock t
                WHERE i.slot_id = t.slot_id
                  AND t.lock_qty > 0
                RETURNING i.slot_id, i.slot_index, t.lock_qty, i.quantity, i.locked_quantity, i.quality
                """;

        return jdbc.query(
                patternBSql,
                new MapSqlParameterSource()
                        .addValue("invId", inventoryId)
                        .addValue("itemCode", itemCode)
                        .addValue("quality", quality)
                        .addValue("needed", needed),
                (rs, rowNum) -> new LockedSlot(
                        UUID.fromString(rs.getString("slot_id")),
                        rs.getShort("slot_index"),
                        rs.getInt("lock_qty"),
                        rs.getInt("quantity"),
                        rs.getInt("locked_quantity"),
                        rs.getShort("quality")
                )
        );
    }

    public void createReservationRecord(
            UUID reservationId,
            UUID playerId,
            String reason,
            UUID refId,
            String status
    ) {
        String sql = """
                INSERT INTO economy.item_reservations
                    (reservation_id, player_id, reason, ref_id, status, resolved_at)
                VALUES
                    (:resvId, :playerId, :reason, :refId, :status, CASE WHEN :status = 'COMMITTED' THEN now() ELSE NULL END)
                """;
        jdbc.update(sql, new MapSqlParameterSource()
                .addValue("resvId", reservationId)
                .addValue("playerId", playerId)
                .addValue("reason", reason)
                .addValue("refId", refId)
                .addValue("status", status));
    }

    public void insertReservationLine(UUID reservationId, UUID slotId, String itemCode, int quantity) {
        String sql = """
                INSERT INTO economy.item_reservation_lines
                    (reservation_id, slot_id, item_code, quantity)
                VALUES
                    (:resvId, :slotId, :itemCode, :qty)
                """;
        jdbc.update(sql, new MapSqlParameterSource()
                .addValue("resvId", reservationId)
                .addValue("slotId", slotId)
                .addValue("itemCode", itemCode)
                .addValue("qty", quantity));
    }

    public InventorySlotDelta consumeLockedSlot(
            UUID inventoryId,
            UUID slotId,
            short slotIndex,
            String itemCode,
            short quality,
            int consumeQty,
            String reason,
            UUID refId
    ) {
        String updateSql = """
                UPDATE economy.inventory_items
                SET quantity        = quantity - :consumeQty,
                    locked_quantity = locked_quantity - :consumeQty,
                    version         = version + 1
                WHERE slot_id = :slotId
                  AND quantity > :consumeQty
                RETURNING quantity, locked_quantity
                """;

        List<int[]> remaining = jdbc.query(
                updateSql,
                new MapSqlParameterSource().addValue("slotId", slotId).addValue("consumeQty", consumeQty),
                (rs, rowNum) -> new int[]{rs.getInt("quantity"), rs.getInt("locked_quantity")}
        );

        int newQty;
        int newLocked;
        if (!remaining.isEmpty()) {
            newQty = remaining.get(0)[0];
            newLocked = remaining.get(0)[1];
        } else {
            jdbc.update(
                    "DELETE FROM economy.inventory_items WHERE slot_id = :slotId AND quantity = :consumeQty",
                    new MapSqlParameterSource().addValue("slotId", slotId).addValue("consumeQty", consumeQty)
            );
            newQty = 0;
            newLocked = 0;
        }

        insertItemTransaction(inventoryId, slotId, itemCode, -consumeQty, reason, refId);
        return new InventorySlotDelta(slotId, slotIndex, itemCode, -consumeQty, newQty, newLocked, quality);
    }

    public long countUnclaimedMailbox(UUID playerId) {
        Long count = jdbc.queryForObject(
                "SELECT COUNT(*) FROM economy.mailbox_items WHERE player_id = :playerId AND claimed = FALSE",
                new MapSqlParameterSource().addValue("playerId", playerId),
                Long.class
        );
        return Optional.ofNullable(count).orElse(0L);
    }

    private void insertItemTransaction(UUID inventoryId, UUID slotId, String itemCode, int delta, String reason, UUID refId) {
        String sql = """
                INSERT INTO economy.item_transactions
                    (inventory_id, slot_id, item_code, delta, reason, ref_id)
                VALUES
                    (:invId, :slotId, :itemCode, :delta, :reason, :refId)
                """;
        jdbc.update(sql, new MapSqlParameterSource()
                .addValue("invId", inventoryId)
                .addValue("slotId", slotId)
                .addValue("itemCode", itemCode)
                .addValue("delta", delta)
                .addValue("reason", reason)
                .addValue("refId", refId));
    }

    public void moveOrSwapSlot(UUID inventoryId, int capacity, int fromSlotIndex, int toSlotIndex, Integer requestedQty) {
        if (fromSlotIndex == toSlotIndex) return;
        if (fromSlotIndex < 0 || fromSlotIndex >= capacity || toSlotIndex < 0 || toSlotIndex >= capacity) {
            throw new IllegalArgumentException("Slot index out of range");
        }

        jdbc.getJdbcOperations().execute(
                "SELECT pg_advisory_xact_lock(hashtext('" + inventoryId + "'))"
        );

        String selectSlotSql = """
                SELECT i.slot_id, i.item_code, i.quantity, i.locked_quantity, i.quality, i.instance_data::text AS instance_json, c.max_stack
                FROM economy.inventory_items i
                JOIN economy.items_catalog c ON c.item_code = i.item_code
                WHERE i.inventory_id = :invId AND i.slot_index = :slotIdx
                FOR UPDATE
                """;

        var fromRows = jdbc.query(selectSlotSql,
                new MapSqlParameterSource().addValue("invId", inventoryId).addValue("slotIdx", (short) fromSlotIndex),
                (rs, rowNum) -> new SlotRow(
                        UUID.fromString(rs.getString("slot_id")),
                        rs.getString("item_code"),
                        rs.getInt("quantity"),
                        rs.getInt("locked_quantity"),
                        rs.getShort("quality"),
                        rs.getString("instance_json"),
                        rs.getInt("max_stack")
                ));
        if (fromRows.isEmpty()) {
            throw new IllegalStateException("SOURCE_SLOT_EMPTY");
        }
        SlotRow from = fromRows.get(0);
        if (from.lockedQuantity() > 0) {
            throw new IllegalStateException("SOURCE_SLOT_LOCKED");
        }

        int moveQty = requestedQty == null ? from.quantity() : requestedQty;
        if (moveQty <= 0 || moveQty > from.quantity()) {
            throw new IllegalArgumentException("INVALID_MOVE_QUANTITY");
        }

        var toRows = jdbc.query(selectSlotSql,
                new MapSqlParameterSource().addValue("invId", inventoryId).addValue("slotIdx", (short) toSlotIndex),
                (rs, rowNum) -> new SlotRow(
                        UUID.fromString(rs.getString("slot_id")),
                        rs.getString("item_code"),
                        rs.getInt("quantity"),
                        rs.getInt("locked_quantity"),
                        rs.getShort("quality"),
                        rs.getString("instance_json"),
                        rs.getInt("max_stack")
                ));

        if (toRows.isEmpty()) {
            if (moveQty == from.quantity()) {
                jdbc.update("UPDATE economy.inventory_items SET slot_index = :toIdx, version = version + 1 WHERE slot_id = :slotId",
                        new MapSqlParameterSource().addValue("toIdx", (short) toSlotIndex).addValue("slotId", from.slotId()));
            } else {
                jdbc.update("UPDATE economy.inventory_items SET quantity = quantity - :qty, version = version + 1 WHERE slot_id = :slotId",
                        new MapSqlParameterSource().addValue("qty", moveQty).addValue("slotId", from.slotId()));
                jdbc.update("""
                        INSERT INTO economy.inventory_items
                            (inventory_id, slot_index, item_code, quantity, locked_quantity, quality, instance_data, version)
                        VALUES
                            (:invId, :toIdx, :itemCode, :qty, 0, :quality, CAST(:inst AS jsonb), 0)
                        """,
                        new MapSqlParameterSource()
                                .addValue("invId", inventoryId)
                                .addValue("toIdx", (short) toSlotIndex)
                                .addValue("itemCode", from.itemCode())
                                .addValue("qty", moveQty)
                                .addValue("quality", from.quality())
                                .addValue("inst", from.instanceJson() != null ? from.instanceJson() : "{}"));
            }
            return;
        }

        SlotRow to = toRows.get(0);
        if (to.lockedQuantity() > 0) {
            throw new IllegalStateException("TARGET_SLOT_LOCKED");
        }

        if (from.itemCode().equals(to.itemCode()) && from.quality() == to.quality() && to.quantity() < from.maxStack()) {
            int transfer = Math.min(moveQty, from.maxStack() - to.quantity());
            jdbc.update("UPDATE economy.inventory_items SET quantity = quantity + :qty, version = version + 1 WHERE slot_id = :slotId",
                    new MapSqlParameterSource().addValue("qty", transfer).addValue("slotId", to.slotId()));
            if (transfer == from.quantity()) {
                jdbc.update("DELETE FROM economy.inventory_items WHERE slot_id = :slotId",
                        new MapSqlParameterSource().addValue("slotId", from.slotId()));
            } else {
                jdbc.update("UPDATE economy.inventory_items SET quantity = quantity - :qty, version = version + 1 WHERE slot_id = :slotId",
                        new MapSqlParameterSource().addValue("qty", transfer).addValue("slotId", from.slotId()));
            }
            return;
        }

        if (moveQty != from.quantity()) {
            throw new IllegalArgumentException("CANNOT_SPLIT_ONTO_OCCUPIED_SLOT");
        }

        // Swap slot payloads cleanly without colliding with UNIQUE(inventory_id, slot_index)
        String updatePayloadSql = """
                UPDATE economy.inventory_items
                SET item_code = :itemCode,
                    quantity = :qty,
                    quality = :quality,
                    instance_data = CAST(:inst AS jsonb),
                    version = version + 1
                WHERE slot_id = :slotId
                """;
        jdbc.update(updatePayloadSql, new MapSqlParameterSource()
                .addValue("slotId", from.slotId())
                .addValue("itemCode", to.itemCode())
                .addValue("qty", to.quantity())
                .addValue("quality", to.quality())
                .addValue("inst", to.instanceJson() != null ? to.instanceJson() : "{}"));
        jdbc.update(updatePayloadSql, new MapSqlParameterSource()
                .addValue("slotId", to.slotId())
                .addValue("itemCode", from.itemCode())
                .addValue("qty", from.quantity())
                .addValue("quality", from.quality())
                .addValue("inst", from.instanceJson() != null ? from.instanceJson() : "{}"));
    }

    private record SlotRow(
            UUID slotId,
            String itemCode,
            int quantity,
            int lockedQuantity,
            short quality,
            String instanceJson,
            int maxStack
    ) {}
}
