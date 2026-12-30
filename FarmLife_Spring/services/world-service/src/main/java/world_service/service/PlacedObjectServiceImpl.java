package world_service.service;

import commonlib.contracts.ItemQuantity;
import commonlib.contracts.ItemReserveRequestedEvent;
import commonlib.contracts.KafkaTopics;
import commonlib.contracts.ReservationResolvedEvent;
import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;
import world_service.dto.ContainerStateRequest;
import world_service.dto.ContainerTransferRequest;
import world_service.dto.PlacedObjectRequest;
import world_service.dto.PlacedObjectResponse;
import world_service.entity.Farm;
import world_service.entity.OutboxEvent;
import world_service.entity.PlacedObject;
import world_service.entity.enums.ObjectType;
import world_service.entity.enums.OutboxStatus;
import world_service.mapper.WorldMapper;
import world_service.repository.FarmRepository;
import world_service.repository.OutboxEventRepository;
import world_service.repository.PlacedObjectRepository;

import java.time.Instant;
import java.time.OffsetDateTime;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;

@Service
@RequiredArgsConstructor
@Slf4j
public class PlacedObjectServiceImpl implements PlacedObjectService {

    private final FarmRepository farmRepository;
    private final PlacedObjectRepository placedObjectRepository;
    private final OutboxEventRepository outboxEventRepository;
    private final WorldMapper mapper;
    private final ObjectMapper objectMapper;

    @Override
    @Transactional
    public List<PlacedObjectResponse> getObjects(UUID farmId) {
        List<PlacedObject> objects = placedObjectRepository.findAllByFarm_FarmId(farmId);
        if (objects.isEmpty()) {
            Optional<Farm> farmOpt = farmRepository.findById(farmId);
            if (farmOpt.isPresent()) {
                Farm farm = farmOpt.get();
                OffsetDateTime now = OffsetDateTime.now();
                objects = placedObjectRepository.saveAll(List.of(
                        PlacedObject.builder()
                                .farm(farm).objectCode("windmill_basic").objectType(ObjectType.MACHINE)
                                .originX(2).originY(2).width((short) 2).height((short) 2).direction((short) 0)
                                .maxCapacity(4).stateMetadata(new HashMap<>(Map.of("machineType", "windmill", "level", 1)))
                                .version(0L).placedAt(now).build(),
                        PlacedObject.builder()
                                .farm(farm).objectCode("chest_wood").objectType(ObjectType.DECORATION)
                                .originX(8).originY(5).width((short) 1).height((short) 1).direction((short) 0)
                                .maxCapacity(24).stateMetadata(new HashMap<>(Map.of("containerType", "Chest", "items", new ArrayList<>())))
                                .version(0L).placedAt(now).build(),
                        PlacedObject.builder()
                                .farm(farm).objectCode("silo_basic").objectType(ObjectType.BUILDING)
                                .originX(10).originY(2).width((short) 2).height((short) 2).direction((short) 0)
                                .maxCapacity(500).stateMetadata(new HashMap<>(Map.of("containerType", "Silo", "items", new ArrayList<>())))
                                .version(0L).placedAt(now).build(),
                        PlacedObject.builder()
                                .farm(farm).objectCode("storage_barn").objectType(ObjectType.BUILDING)
                                .originX(13).originY(2).width((short) 3).height((short) 2).direction((short) 0)
                                .maxCapacity(60).stateMetadata(new HashMap<>(Map.of("containerType", "Storage", "items", new ArrayList<>())))
                                .version(0L).placedAt(now).build()
                ));
            }
        }
        return objects.stream()
                .map(mapper::toPlacedObjectResponse)
                .toList();
    }

    @Override
    @Transactional
    public PlacedObjectResponse placeObject(UUID farmId, UUID playerId, PlacedObjectRequest request) {
        Farm farm = farmRepository.findById(farmId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.FARM_NOT_FOUND, "Farm not found: " + farmId));

        ObjectType type;
        try {
            type = ObjectType.valueOf(request.objectType().toUpperCase());
        } catch (IllegalArgumentException e) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Invalid object type: " + request.objectType());
        }

        short width = request.width() != null ? request.width() : 1;
        short height = request.height() != null ? request.height() : 1;
        short direction = request.direction() != null ? request.direction() : 0;

        // Check boundary
        if (request.originX() < 0 || request.originY() < 0
                || request.originX() + width > farm.getGridWidth()
                || request.originY() + height > farm.getGridHeight()) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Object exceeds farm grid boundaries: (" + farm.getGridWidth() + "x" + farm.getGridHeight() + ")");
        }

        OffsetDateTime now = OffsetDateTime.now();
        PlacedObject obj = PlacedObject.builder()
                .farm(farm)
                .objectCode(request.objectCode())
                .objectType(type)
                .originX(request.originX())
                .originY(request.originY())
                .width(width)
                .height(height)
                .direction(direction)
                .maxCapacity(request.maxCapacity())
                .stateMetadata(request.stateMetadata() != null ? request.stateMetadata() : new HashMap<>())
                .version(0L)
                .placedAt(now)
                .build();

        try {
            PlacedObject saved = placedObjectRepository.save(obj);
            log.info("Placed object {} at ({},{}) on farm {}", saved.getObjectId(), request.originX(), request.originY(), farmId);
            return mapper.toPlacedObjectResponse(saved);
        } catch (Exception e) {
            log.error("Failed to place object on farm {}", farmId, e);
            throw new BusinessException(CommonErrorCode.OBJECT_OVERLAP, "Object placement overlaps with an existing building/machine");
        }
    }

    @Override
    @Transactional
    public void removeObject(UUID farmId, UUID objectId, UUID playerId) {
        PlacedObject obj = placedObjectRepository.findByIdForUpdate(objectId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Placed object not found: " + objectId));

        if (!obj.getFarm().getFarmId().equals(farmId)) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Object does not belong to farm: " + farmId);
        }

        placedObjectRepository.delete(obj);
        log.info("Removed placed object {} from farm {}", objectId, farmId);
    }

    @Override
    @Transactional
    public PlacedObjectResponse updateObjectState(UUID farmId, UUID objectId, UUID playerId, ContainerStateRequest request) {
        PlacedObject obj = getValidatedContainer(farmId, objectId, playerId);
        Map<String, Object> nextMeta = obj.getStateMetadata() != null ? new HashMap<>(obj.getStateMetadata()) : new HashMap<>();
        Map<String, Object> safe = new HashMap<>(request.stateMetadata());
        safe.remove("items");
        safe.remove("pendingDeposits");
        safe.remove("containerType");
        nextMeta.putAll(safe);
        obj.setStateMetadata(nextMeta);
        return mapper.toPlacedObjectResponse(placedObjectRepository.save(obj));
    }

    @Override
    @Transactional
    @SuppressWarnings("unchecked")
    public PlacedObjectResponse depositToContainer(UUID farmId, UUID objectId, UUID playerId, ContainerTransferRequest request) {
        PlacedObject obj = getValidatedContainer(farmId, objectId, playerId);
        String code = obj.getObjectCode().toLowerCase();
        String itemCode = request.itemCode().trim();
        short quality = request.quality() > 0 ? request.quality() : (short) 100;

        if (code.contains("silo")) {
            boolean allowedInSilo = itemCode.startsWith("crop_") || itemCode.startsWith("seed_")
                    || itemCode.equals("item_animal_feed") || itemCode.equals("item_flour") || itemCode.equals("item_cornmeal");
            if (!allowedInSilo) {
                throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Silo chỉ chứa được nông sản, hạt giống hoặc thức ăn gia súc");
            }
        }

        Map<String, Object> meta = obj.getStateMetadata() != null ? new HashMap<>(obj.getStateMetadata()) : new HashMap<>();
        List<Map<String, Object>> items = extractItemsList(meta);
        Map<String, Object> pending = meta.get("pendingDeposits") instanceof Map<?, ?> pm
                ? new HashMap<>((Map<String, Object>) pm) : new HashMap<>();
        int maxCap = obj.getMaxCapacity() != null ? obj.getMaxCapacity() : 24;

        if (code.contains("silo")) {
            int currentQty = items.stream().mapToInt(m -> ((Number) m.getOrDefault("quantity", 0)).intValue()).sum();
            int pendingQty = pending.values().stream()
                    .filter(v -> v instanceof Map<?, ?>)
                    .mapToInt(v -> {
                        Object qv = ((Map<?, ?>) v).get("quantity");
                        return qv instanceof Number n ? n.intValue() : 0;
                    })
                    .sum();
            if (currentQty + pendingQty + request.quantity() > maxCap) {
                throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Silo đã đầy sức chứa (" + maxCap + ")");
            }
        } else {
            Set<String> occupiedItemKeys = new HashSet<>();
            for (Map<String, Object> m : items) {
                Object ic = m.get("itemCode");
                int q = ((Number) m.getOrDefault("quality", 100)).intValue();
                if (ic != null) occupiedItemKeys.add(ic + ":" + q);
            }
            for (Object v : pending.values()) {
                if (v instanceof Map<?, ?> pmEntry) {
                    Object ic = pmEntry.get("itemCode");
                    Object qv = pmEntry.get("quality");
                    int q = qv instanceof Number n ? n.intValue() : 100;
                    if (ic != null) occupiedItemKeys.add(ic + ":" + q);
                }
            }
            String targetKey = itemCode + ":" + quality;
            if (!occupiedItemKeys.contains(targetKey) && occupiedItemKeys.size() >= maxCap) {
                throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Rương/Kho đã đầy ô chứa (" + maxCap + ")");
            }
        }

        UUID reservationId = UUID.randomUUID();
        Map<String, Object> depositEntry = new HashMap<>();
        depositEntry.put("itemCode", itemCode);
        depositEntry.put("quantity", request.quantity());
        depositEntry.put("quality", (int) quality);
        depositEntry.put("slotIndex", request.slotIndex());
        pending.put(reservationId.toString(), depositEntry);
        meta.put("pendingDeposits", pending);
        obj.setStateMetadata(meta);
        PlacedObject saved = placedObjectRepository.save(obj);

        UUID eventId = UUID.randomUUID();
        ItemReserveRequestedEvent reserveEvent = new ItemReserveRequestedEvent(
                eventId,
                reservationId,
                playerId,
                "TRADE_OFFER",
                objectId,
                List.of(ItemQuantity.anyQuality(itemCode, request.quantity())),
                Instant.now()
        );
        Map<String, Object> payload = objectMapper.convertValue(reserveEvent, new TypeReference<Map<String, Object>>() {});
        outboxEventRepository.save(OutboxEvent.builder()
                .eventId(eventId)
                .aggregateType("CONTAINER")
                .aggregateId(objectId.toString())
                .eventType(KafkaTopics.ITEM_RESERVE_REQUESTED)
                .payload(payload)
                .status(OutboxStatus.PENDING)
                .retryCount((short) 0)
                .createdAt(OffsetDateTime.now())
                .build());

        log.info("Requested deposit of {} x {} into container {} (reservation {})", request.quantity(), itemCode, objectId, reservationId);
        return mapper.toPlacedObjectResponse(saved);
    }

    @Override
    @Transactional
    public PlacedObjectResponse withdrawFromContainer(UUID farmId, UUID objectId, UUID playerId, ContainerTransferRequest request) {
        PlacedObject obj = getValidatedContainer(farmId, objectId, playerId);
        Map<String, Object> meta = obj.getStateMetadata() != null ? new HashMap<>(obj.getStateMetadata()) : new HashMap<>();
        List<Map<String, Object>> items = extractItemsList(meta);

        String targetCode = request.itemCode().trim();
        short quality = request.quality();
        int remainingToTake = request.quantity();

        List<Map<String, Object>> nextItems = new ArrayList<>();
        int totalRemoved = 0;
        Map<Integer, Integer> takenByQuality = new HashMap<>();
        for (Map<String, Object> entry : items) {
            String code = String.valueOf(entry.get("itemCode"));
            int q = ((Number) entry.getOrDefault("quality", 100)).intValue();
            int qty = ((Number) entry.getOrDefault("quantity", 0)).intValue();
            if (remainingToTake > 0 && targetCode.equals(code) && (quality == 0 || q == quality)) {
                int take = Math.min(qty, remainingToTake);
                remainingToTake -= take;
                totalRemoved += take;
                int grantQuality = q > 0 ? q : 100;
                takenByQuality.merge(grantQuality, take, Integer::sum);
                int left = qty - take;
                if (left > 0) {
                    Map<String, Object> updated = new HashMap<>(entry);
                    updated.put("quantity", left);
                    nextItems.add(updated);
                }
            } else {
                nextItems.add(entry);
            }
        }

        if (totalRemoved < request.quantity()) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_ITEMS, "Không đủ vật phẩm trong kho: " + targetCode);
        }

        meta.put("items", nextItems);
        obj.setStateMetadata(meta);
        PlacedObject saved = placedObjectRepository.save(obj);

        for (Map.Entry<Integer, Integer> taken : takenByQuality.entrySet()) {
            UUID eventId = UUID.randomUUID();
            Map<String, Object> grantPayload = new HashMap<>();
            grantPayload.put("eventId", eventId.toString());
            grantPayload.put("playerId", playerId.toString());
            grantPayload.put("itemCode", targetCode);
            grantPayload.put("quantity", taken.getValue());
            grantPayload.put("quality", taken.getKey());
            grantPayload.put("reason", "CONTAINER_WITHDRAW");
            grantPayload.put("refId", objectId.toString());
            outboxEventRepository.save(OutboxEvent.builder()
                    .eventId(eventId)
                    .aggregateType("CONTAINER")
                    .aggregateId(objectId.toString())
                    .eventType("farmlife.world.item-granted.v1")
                    .payload(grantPayload)
                    .status(OutboxStatus.PENDING)
                    .retryCount((short) 0)
                    .createdAt(OffsetDateTime.now())
                    .build());
        }

        log.info("Withdrew {} x {} from container {} to player {}", totalRemoved, targetCode, objectId, playerId);
        return mapper.toPlacedObjectResponse(saved);
    }

    @Override
    @Transactional
    @SuppressWarnings("unchecked")
    public void handleContainerReservationResolved(ReservationResolvedEvent event) {
        if (event.refId() == null) return;
        Optional<PlacedObject> opt = placedObjectRepository.findByIdForUpdate(event.refId());
        if (opt.isEmpty()) return;

        PlacedObject obj = opt.get();
        Map<String, Object> meta = obj.getStateMetadata() != null ? new HashMap<>(obj.getStateMetadata()) : new HashMap<>();
        Map<String, Object> pending = meta.get("pendingDeposits") instanceof Map<?, ?> pm
                ? new HashMap<>((Map<String, Object>) pm) : new HashMap<>();
        Object rawEntry = pending.remove(event.reservationId().toString());
        if (rawEntry == null) {
            log.debug("Ignoring reservation {} for container {} (not pending)", event.reservationId(), event.refId());
            return;
        }
        meta.put("pendingDeposits", pending);

        if (event.success() && event.items() != null) {
            List<Map<String, Object>> items = extractItemsList(meta);
            int maxCap = obj.getMaxCapacity() != null ? obj.getMaxCapacity() : 24;
            Integer requestedSlot = rawEntry instanceof Map<?, ?> rm && rm.get("slotIndex") instanceof Number n
                    ? n.intValue() : null;
            for (ItemQuantity iq : event.items()) {
                mergeItemIntoContainer(items, iq.itemCode(), iq.quantity(), iq.quality(), requestedSlot, maxCap);
            }
            meta.put("items", items);
        }

        obj.setStateMetadata(meta);
        placedObjectRepository.save(obj);
    }

    private PlacedObject getValidatedContainer(UUID farmId, UUID objectId, UUID playerId) {
        PlacedObject obj = placedObjectRepository.findByIdForUpdate(objectId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Placed object not found: " + objectId));
        if (!obj.getFarm().getFarmId().equals(farmId)) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Object does not belong to farm: " + farmId);
        }
        if (!obj.getFarm().getPlayerId().equals(playerId)) {
            throw new BusinessException(CommonErrorCode.FORBIDDEN, "Not owner of farm: " + farmId);
        }
        return obj;
    }

    @SuppressWarnings("unchecked")
    private List<Map<String, Object>> extractItemsList(Map<String, Object> meta) {
        List<Map<String, Object>> result = new ArrayList<>();
        if (meta.get("items") instanceof List<?> rawList) {
            for (Object o : rawList) {
                if (o instanceof Map<?, ?> m) {
                    result.add(new HashMap<>((Map<String, Object>) m));
                }
            }
        }
        return result;
    }

    private void mergeItemIntoContainer(List<Map<String, Object>> items, String itemCode, int qty, short quality, Integer preferredSlot, int maxCap) {
        for (Map<String, Object> m : items) {
            if (itemCode.equals(m.get("itemCode")) && ((Number) m.getOrDefault("quality", 100)).intValue() == quality) {
                int current = ((Number) m.getOrDefault("quantity", 0)).intValue();
                m.put("quantity", current + qty);
                return;
            }
        }
        Set<Integer> usedSlots = new HashSet<>();
        for (Map<String, Object> m : items) {
            if (m.get("slotIndex") instanceof Number n) {
                usedSlots.add(n.intValue());
            }
        }
        int nextSlot = -1;
        if (preferredSlot != null && preferredSlot >= 0 && !usedSlots.contains(preferredSlot)) {
            nextSlot = preferredSlot;
        } else {
            for (int i = 0; i < Math.max(maxCap, items.size() + 16); i++) {
                if (!usedSlots.contains(i)) {
                    nextSlot = i;
                    break;
                }
            }
        }
        if (nextSlot < 0) nextSlot = items.size();

        Map<String, Object> newEntry = new HashMap<>();
        newEntry.put("slotIndex", nextSlot);
        newEntry.put("itemCode", itemCode);
        newEntry.put("quantity", qty);
        newEntry.put("quality", (int) quality);
        items.add(newEntry);
    }
}
