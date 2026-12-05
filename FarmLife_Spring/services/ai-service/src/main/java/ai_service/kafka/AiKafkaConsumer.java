package ai_service.kafka;

import ai_service.entity.ProcessedEvent;
import ai_service.repository.ProcessedEventRepository;
import ai_service.service.MarketRumorService;
import ai_service.service.QuestGeneratorService;
import commonlib.contracts.KafkaTopics;
import commonlib.contracts.MarketPriceTickEvent;
import commonlib.contracts.PlayerCreatedEvent;
import commonlib.contracts.PlaystyleUpdatedEvent;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.kafka.annotation.KafkaListener;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.databind.ObjectMapper;

import java.time.Instant;
import java.util.UUID;

@Component
@RequiredArgsConstructor
@Slf4j
public class AiKafkaConsumer {

    public static final String CONSUMER_GROUP = "ai-service-group";
    private static final String DEFAULT_QUEST_NPC = "npc_mayor_elder";

    private final ProcessedEventRepository processedEventRepository;
    private final QuestGeneratorService questGeneratorService;
    private final MarketRumorService marketRumorService;
    private final ObjectMapper objectMapper;

    @KafkaListener(topics = KafkaTopics.PLAYER_CREATED, groupId = CONSUMER_GROUP)
    @Transactional
    public void handlePlayerCreated(String message) {
        try {
            PlayerCreatedEvent event = parsePayload(message, PlayerCreatedEvent.class);
            if (isAlreadyProcessed(event.eventId())) return;

            log.info("Received PlayerCreatedEvent for player {} ({})", event.playerId(), event.displayName());
            questGeneratorService.ensureStarterOrPlaystyleQuest(
                    event.playerId(),
                    DEFAULT_QUEST_NPC,
                    "casual",
                    event.eventId()
            );

            markProcessed(event.eventId());
        } catch (Exception e) {
            log.error("Failed to handle PlayerCreatedEvent in ai-service: {}", message, e);
            throw new RuntimeException(e);
        }
    }

    @KafkaListener(topics = KafkaTopics.PLAYSTYLE_UPDATED, groupId = CONSUMER_GROUP)
    @Transactional
    public void handlePlaystyleUpdated(String message) {
        try {
            PlaystyleUpdatedEvent event = parsePayload(message, PlaystyleUpdatedEvent.class);
            if (isAlreadyProcessed(event.eventId())) return;

            log.info("Received playstyle update for player {}: tag={}", event.playerId(), event.playStyleTag());
            questGeneratorService.ensureStarterOrPlaystyleQuest(
                    event.playerId(),
                    DEFAULT_QUEST_NPC,
                    event.playStyleTag(),
                    event.eventId()
            );

            markProcessed(event.eventId());
            log.info("Processed PlaystyleUpdatedEvent for player {}", event.playerId());
        } catch (Exception e) {
            log.error("Failed to handle PlaystyleUpdatedEvent in ai-service: {}", message, e);
            throw new RuntimeException(e);
        }
    }

    @KafkaListener(topics = KafkaTopics.MARKET_PRICE_TICK, groupId = CONSUMER_GROUP)
    @Transactional
    public void handleMarketPriceTick(String message) {
        try {
            MarketPriceTickEvent event = parsePayload(message, MarketPriceTickEvent.class);
            if (isAlreadyProcessed(event.eventId())) return;

            marketRumorService.evaluateAndPublishRumor(event);
            markProcessed(event.eventId());
        } catch (Exception e) {
            log.error("Failed to handle MarketPriceTickEvent in ai-service: {}", message, e);
            throw new RuntimeException(e);
        }
    }

    private boolean isAlreadyProcessed(UUID eventId) {
        return processedEventRepository.existsById(new ProcessedEvent.ProcessedEventId(eventId, CONSUMER_GROUP));
    }

    private void markProcessed(UUID eventId) {
        ProcessedEvent processedEvent = ProcessedEvent.builder()
                .eventId(eventId)
                .consumerGroup(CONSUMER_GROUP)
                .processedAt(Instant.now())
                .build();
        processedEventRepository.save(processedEvent);
    }

    private <T> T parsePayload(String message, Class<T> targetClass) throws Exception {
        if (message.contains("\"payload\":") && message.contains("\"eventId\":")) {
            var node = objectMapper.readTree(message);
            if (node.has("payload")) {
                return objectMapper.treeToValue(node.get("payload"), targetClass);
            }
        }
        return objectMapper.readValue(message, targetClass);
    }
}
