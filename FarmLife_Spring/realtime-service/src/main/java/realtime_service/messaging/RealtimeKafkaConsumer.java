package realtime_service.messaging;

import commonlib.contracts.EventEnvelope;
import commonlib.contracts.KafkaTopics;
import commonlib.contracts.InventoryUpdatedEvent;
import commonlib.contracts.ReservationResolvedEvent;
import realtime_service.redis.RedisWsPublisher;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.kafka.annotation.KafkaListener;
import org.springframework.stereotype.Component;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;
import commonlib.contracts.MarketPriceTickEvent;

@Slf4j
@Component
@RequiredArgsConstructor
public class RealtimeKafkaConsumer {

    private final RedisWsPublisher redisWsPublisher;
    private final ObjectMapper objectMapper;

    @KafkaListener(
            topics = KafkaTopics.INVENTORY_UPDATED_V1,
            groupId = "${spring.kafka.consumer.group-id:realtime-service}"
    )
    public void onInventoryUpdated(String rawMessage) throws Exception {

        EventEnvelope<InventoryUpdatedEvent> envelope =
                objectMapper.readValue(
                        rawMessage,
                        new TypeReference<>() {}
                );

        InventoryUpdatedEvent payload = envelope.payload();

        redisWsPublisher.pushToUser(
                payload.playerId().toString(),
                "/queue/inventory",
                KafkaTopics.INVENTORY_UPDATED_V1,
                payload
        );

        log.debug(
                "Forwarded inventory update to player {} (slots={}, overflow={})",
                payload.playerId(),
                payload.slots().size(),
                payload.overflowToMailbox()
        );
    }

    @KafkaListener(
            topics = KafkaTopics.RESERVATION_RESOLVED_V1,
            groupId = "${spring.kafka.consumer.group-id:realtime-service}"
    )
    public void onReservationResolved(String rawMessage) throws Exception {

        EventEnvelope<ReservationResolvedEvent> envelope =
                objectMapper.readValue(
                        rawMessage,
                        new TypeReference<>() {}
                );

        ReservationResolvedEvent payload = envelope.payload();

        redisWsPublisher.pushToUser(
                payload.playerId().toString(),
                "/queue/farm",
                KafkaTopics.RESERVATION_RESOLVED_V1,
                payload
        );

        log.debug(
                "Forwarded reservation resolution (success={}) to player {}",
                payload.success(),
                payload.playerId()
        );
    }

    @KafkaListener(
            topics = KafkaTopics.MARKET_PRICE_TICK_V1,
            groupId = "${spring.kafka.consumer.group-id:realtime-service}"
    )
    public void onMarketPriceTick(String rawMessage) throws Exception {
        EventEnvelope<MarketPriceTickEvent> envelope =
                objectMapper.readValue(
                        rawMessage,
                        new TypeReference<>() {}
                );

        MarketPriceTickEvent payload = envelope.payload();

        redisWsPublisher.pushToTopic(
                "/topic/market",
                KafkaTopics.MARKET_PRICE_TICK_V1,
                payload
        );

        log.debug(
                "Forwarded market tick {} {} -> {} ({}%)",
                payload.itemCode(), payload.oldPrice(), payload.newPrice(), payload.percentChange()
        );
    }

}