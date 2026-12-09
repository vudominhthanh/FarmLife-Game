package economy_service.kafka;

import commonlib.contracts.EventEnvelope;
import commonlib.contracts.KafkaTopics;
import commonlib.contracts.CropHarvestedEvent;
import commonlib.contracts.ItemReserveRequestedEvent;
import commonlib.contracts.PlayerCreatedEvent;
import commonlib.contracts.ReservationResolvedEvent;
import economy_service.dto.ReserveOutcome;
import economy_service.entity.ProcessedEvent;
import economy_service.entity.enums.MailboxSourceType;
import economy_service.outbox.EconomyOutboxService;
import economy_service.repository.ProcessedEventRepository;
import economy_service.service.EconomyInventoryService;
import economy_service.service.WalletService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.kafka.annotation.KafkaListener;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;

import java.util.UUID;

@Slf4j
@Component
@RequiredArgsConstructor
public class EconomyKafkaConsumers {

    private final EconomyInventoryService inventoryService;
    private final WalletService walletService;
    private final ProcessedEventRepository processedEventRepository;
    private final EconomyOutboxService outboxService;
    private final ObjectMapper objectMapper;

    @Value("${spring.kafka.consumer.group-id:economy-service}")
    private String consumerGroup;

    @KafkaListener(topics = KafkaTopics.PLAYER_CREATED, groupId = "${spring.kafka.consumer.group-id:economy-service}")
    @Transactional
    public void onPlayerCreated(String rawMessage) throws Exception {
        EventEnvelope<PlayerCreatedEvent> envelope = objectMapper.readValue(
                rawMessage, new TypeReference<>() {});

        if (processedEventRepository.existsByEventIdAndConsumerGroup(envelope.eventId(), consumerGroup)) {
            return;
        }

        inventoryService.provisionNewPlayerEconomy(envelope.payload());
        markProcessed(envelope.eventId());
    }

    @KafkaListener(topics = KafkaTopics.ITEM_RESERVE_REQUESTED, groupId = "${spring.kafka.consumer.group-id:economy-service}")
    @Transactional
    public void onItemReserveRequested(String rawMessage) throws Exception {
        EventEnvelope<ItemReserveRequestedEvent> envelope = objectMapper.readValue(
                rawMessage, new TypeReference<>() {});

        if (processedEventRepository.existsByEventIdAndConsumerGroup(envelope.eventId(), consumerGroup)) {
            return;
        }

        ItemReserveRequestedEvent payload = envelope.payload();

        if ("BUY_ANIMAL".equals(payload.reason())) {
            long price = payload.items() != null && !payload.items().isEmpty()
                    ? payload.items().get(0).quantity() : 0L;
            boolean paid = price > 0 && walletService.spendGold(payload.playerId(), price, "BUY_ANIMAL");
            outboxService.enqueue(
                    KafkaTopics.RESERVATION_RESOLVED,
                    "RESERVATION",
                    payload.playerId().toString(),
                    new ReservationResolvedEvent(
                            payload.reservationId(),
                            payload.playerId(),
                            payload.reason(),
                            payload.refId(),
                            paid,
                            paid ? null : "INSUFFICIENT_FUNDS",
                            payload.items()
                    )
            );
            markProcessed(envelope.eventId());
            return;
        }

        ReserveOutcome outcome = inventoryService.reserveAndCommitItems(payload);
        if (!outcome.success()) {
            log.info("Reservation {} failed for player {}: {}",
                    payload.reservationId(), payload.playerId(), outcome.failureReason());
            outboxService.enqueue(
                    KafkaTopics.RESERVATION_RESOLVED,
                    "RESERVATION",
                    payload.playerId().toString(),
                    new ReservationResolvedEvent(
                            payload.reservationId(),
                            payload.playerId(),
                            payload.reason(),
                            payload.refId(),
                            false,
                            outcome.failureReason(),
                            payload.items()
                    )
            );
        }

        markProcessed(envelope.eventId());
    }

    @KafkaListener(topics = KafkaTopics.CROP_HARVESTED, groupId = "${spring.kafka.consumer.group-id:economy-service}")
    @Transactional
    public void onCropHarvested(String rawMessage) throws Exception {
        EventEnvelope<CropHarvestedEvent> envelope = objectMapper.readValue(
                rawMessage, new TypeReference<>() {});

        if (processedEventRepository.existsByEventIdAndConsumerGroup(envelope.eventId(), consumerGroup)) {
            return;
        }

        inventoryService.handleCropHarvested(envelope.payload());
        markProcessed(envelope.eventId());
    }

    @KafkaListener(topics = "farmlife.world.item-granted.v1", groupId = "${spring.kafka.consumer.group-id:economy-service}")
    @Transactional
    public void onWorldItemGranted(String rawMessage) throws Exception {
        var root = objectMapper.readTree(rawMessage);
        UUID eventId = root.hasNonNull("eventId")
                ? UUID.fromString(root.get("eventId").asString())
                : UUID.randomUUID();
        if (processedEventRepository.existsByEventIdAndConsumerGroup(eventId, consumerGroup)) {
            return;
        }

        var payload = root.has("payload") ? root.get("payload") : root;
        UUID playerId = UUID.fromString(payload.get("playerId").asString());
        String itemCode = payload.get("itemCode").asString();
        int quantity = payload.get("quantity").asInt(1);
        int quality = payload.has("quality") ? payload.get("quality").asInt(100) : 100;
        String reason = payload.hasNonNull("reason") ? payload.get("reason").asString() : "WORLD_GRANT";
        UUID refId = payload.hasNonNull("refId") ? UUID.fromString(payload.get("refId").asString()) : eventId;

        MailboxSourceType sourceType = reason.startsWith("CRAFT")
                ? MailboxSourceType.CRAFT_OVERFLOW
                : MailboxSourceType.SYSTEM_GIFT;

        inventoryService.addItem(playerId, itemCode, quantity, quality, sourceType, refId);
        markProcessed(eventId);
        log.info("Granted {} x {} to player {} (reason={})", quantity, itemCode, playerId, reason);
    }

    @KafkaListener(topics = "farmlife.social.quest-completed.v1", groupId = "${spring.kafka.consumer.group-id:economy-service}")
    @Transactional
    public void onQuestCompleted(String rawMessage) throws Exception {
        var root = objectMapper.readTree(rawMessage);
        UUID eventId = root.hasNonNull("eventId")
                ? UUID.fromString(root.get("eventId").asString())
                : UUID.randomUUID();
        if (processedEventRepository.existsByEventIdAndConsumerGroup(eventId, consumerGroup)) {
            return;
        }

        var payload = root.has("payload") ? root.get("payload") : root;
        if (payload.hasNonNull("playerId") && payload.has("reward")) {
            UUID playerId = UUID.fromString(payload.get("playerId").asString());
            UUID questRef = payload.hasNonNull("playerQuestId")
                    ? UUID.fromString(payload.get("playerQuestId").asString())
                    : eventId;
            var reward = payload.get("reward");
            long coins = reward.has("coins") ? reward.get("coins").asLong(0L) : 0L;
            if (coins > 0) {
                walletService.addGold(playerId, coins, "QUEST_REWARD");
            }
            if (reward.has("items") && reward.get("items").isObject()) {
                for (var entry : reward.get("items").properties()) {
                    int qty = entry.getValue().asInt(0);
                    if (qty > 0) {
                        inventoryService.addItem(playerId, entry.getKey(), qty, 100, MailboxSourceType.QUEST_REWARD, questRef);
                    }
                }
            }
        }
        markProcessed(eventId);
    }

    private void markProcessed(UUID eventId) {
        processedEventRepository.save(ProcessedEvent.builder()
                .eventId(eventId)
                .consumerGroup(consumerGroup)
                .build());
    }
}
