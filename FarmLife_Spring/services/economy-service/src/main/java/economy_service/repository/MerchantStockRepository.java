package economy_service.repository;

import lombok.RequiredArgsConstructor;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
@RequiredArgsConstructor
public class MerchantStockRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public int ensureAndGetRemaining(long bucket, String itemCode, int initialStock) {
        jdbc.update("""
                INSERT INTO economy.npc_merchant_stock(bucket, item_code, initial_stock, sold_quantity)
                VALUES (:bucket, :itemCode, :initialStock, 0)
                ON CONFLICT (bucket, item_code) DO NOTHING
                """, new MapSqlParameterSource()
                .addValue("bucket", bucket)
                .addValue("itemCode", itemCode)
                .addValue("initialStock", initialStock));
        return remaining(bucket, itemCode);
    }

    public int remaining(long bucket, String itemCode) {
        Integer value = jdbc.queryForObject("""
                SELECT initial_stock - sold_quantity
                FROM economy.npc_merchant_stock
                WHERE bucket = :bucket AND item_code = :itemCode
                """, new MapSqlParameterSource()
                .addValue("bucket", bucket)
                .addValue("itemCode", itemCode), Integer.class);
        return value == null ? 0 : value;
    }

    /** Trả stock còn lại sau khi mua, hoặc -1 nếu không đủ stock. */
    public int tryConsume(long bucket, String itemCode, int quantity) {
        List<Integer> rows = jdbc.query("""
                UPDATE economy.npc_merchant_stock
                SET sold_quantity = sold_quantity + :qty, updated_at = now()
                WHERE bucket = :bucket
                  AND item_code = :itemCode
                  AND sold_quantity + :qty <= initial_stock
                RETURNING initial_stock - sold_quantity
                """, new MapSqlParameterSource()
                        .addValue("bucket", bucket)
                        .addValue("itemCode", itemCode)
                        .addValue("qty", quantity),
                (rs, rowNum) -> rs.getInt(1));
        return rows.isEmpty() ? -1 : rows.get(0);
    }
}