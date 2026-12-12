package economy_service.scheduler;

import commonlib.contracts.KafkaTopics;
import commonlib.contracts.MarketPriceTickEvent;
import economy_service.entity.MarketTicker;
import economy_service.entity.PriceCandle;
import economy_service.outbox.EconomyOutboxService;
import economy_service.repository.MarketTickerRepository;
import economy_service.repository.PriceCandleRepository;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Transactional;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;

@Component
@RequiredArgsConstructor
@Slf4j
public class QLearningPricingScheduler {

    private final MarketTickerRepository tickerRepository;
    private final PriceCandleRepository candleRepository;
    private final EconomyOutboxService outboxService;

    @Scheduled(fixedDelayString = "${farmlife.market.tick-interval-ms:900000}")
    @Transactional
    public void executeQLearningMarketTick() {
        List<MarketTicker> tickers = tickerRepository.findAll();
        if (tickers.isEmpty()) return;

        Instant now = Instant.now();
        Instant bucketTime = now.truncatedTo(ChronoUnit.MINUTES);

        for (MarketTicker ticker : tickers) {
            long oldPrice = ticker.getCurrentPrice();
            long supply = ticker.getSupplyVolume24h();
            long demand = ticker.getDemandVolume24h();

            // Period counters: only trades since the previous tick count.
            double imbalance = (supply + demand == 0)
                    ? 0.0
                    : (double) (demand - supply) / (double) (demand + supply + 1);

            double vol = ticker.getVolatilityFactor() != null ? ticker.getVolatilityFactor().doubleValue() : 0.05;
            long newPrice = Math.round(oldPrice * (1.0 + imbalance * vol));

            // Minimum 1-coin step so cheap items do not get stuck by rounding.
            if (newPrice == oldPrice && Math.abs(imbalance) >= 0.05) {
                newPrice = oldPrice + (imbalance > 0 ? 1 : -1);
            }
            if (newPrice < ticker.getMinPrice()) newPrice = ticker.getMinPrice();
            if (newPrice > ticker.getMaxPrice()) newPrice = ticker.getMaxPrice();

            double percentChange = oldPrice > 0 ? ((double) (newPrice - oldPrice) / oldPrice) * 100.0 : 0.0;
            String trend = newPrice > oldPrice ? "UP" : (newPrice < oldPrice ? "DOWN" : "STABLE");

            Map<String, Object> aiState = ticker.getAiState() != null ? new HashMap<>(ticker.getAiState()) : new HashMap<>();
            aiState.put("trend", trend);
            aiState.put("lastImbalance", imbalance);
            aiState.put("lastPercentChange", percentChange);
            aiState.put("lastSupply", supply);
            aiState.put("lastDemand", demand);
            aiState.put("lastTickTime", now.toString());
            aiState.put("totalTicks", ((Number) aiState.getOrDefault("totalTicks", 0)).intValue() + 1);

            ticker.setCurrentPrice(newPrice);
            ticker.setAiState(aiState);
            ticker.setLastAiTrainedAt(now);
            // Start a fresh period: old supply/demand must not move the next tick.
            ticker.setSupplyVolume24h(0L);
            ticker.setDemandVolume24h(0L);
            tickerRepository.save(ticker);

            PriceCandle candle = PriceCandle.builder()
                    .itemCode(ticker.getItemCode())
                    .bucketTime(bucketTime)
                    .openPrice(oldPrice)
                    .highPrice(Math.max(oldPrice, newPrice))
                    .lowPrice(Math.min(oldPrice, newPrice))
                    .closePrice(newPrice)
                    .volumeTraded(supply + demand)
                    .build();
            candleRepository.save(candle);

            if (oldPrice != newPrice) {
                UUID eventId = UUID.randomUUID();
                MarketPriceTickEvent event = new MarketPriceTickEvent(
                        eventId,
                        ticker.getItemCode(),
                        oldPrice,
                        newPrice,
                        percentChange,
                        supply,
                        demand,
                        now
                );
                outboxService.enqueue(KafkaTopics.MARKET_PRICE_TICK, "MARKET_TICK", ticker.getItemCode(), event);
                log.info("Market ticked for {}: old={}, new={} ({}%)", ticker.getItemCode(), oldPrice, newPrice, String.format("%.2f", percentChange));
            }
        }
    }
}
