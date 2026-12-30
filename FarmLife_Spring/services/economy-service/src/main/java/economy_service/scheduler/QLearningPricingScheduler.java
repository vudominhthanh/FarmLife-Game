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

            Map<String, Object> aiState = ticker.getAiState() != null ? new HashMap<>(ticker.getAiState()) : new HashMap<>();
            long totalTicks = aiState.get("totalTicks") instanceof Number n ? n.longValue() : 0L;
            QLearningPricingAgent agent = new QLearningPricingAgent(aiState, null);
            int state = QLearningPricingAgent.stateOf(imbalance, oldPrice, ticker.getMinPrice(), ticker.getMaxPrice());

            // 1) Score the previous tick's action with this period's real supply/demand,
            //    then apply the Q-Learning update Q(s,a) += alpha[r + gamma*maxQ(s') - Q(s,a)].
            Double lastReward = null;
            if (aiState.get("prevState") instanceof Number ps && aiState.get("prevAction") instanceof Number pa) {
                double prevImbalance = aiState.get("prevImbalance") instanceof Number v ? v.doubleValue() : 0.0;
                long prevVolume = aiState.get("prevVolume") instanceof Number v ? v.longValue() : 0L;
                double prevPercent = aiState.get("prevPercentChange") instanceof Number v ? v.doubleValue() : 0.0;
                boolean prevHitBound = Boolean.TRUE.equals(aiState.get("prevHitBound"));
                lastReward = QLearningPricingAgent.reward(prevImbalance, imbalance, supply + demand, prevVolume, prevPercent, prevHitBound);
                agent.update(ps.intValue(), pa.intValue(), lastReward, state);
            }

            // 2) Choose this tick's price adjustment with epsilon-greedy policy.
            int action = agent.chooseAction(state, totalTicks);
            double actionPercent = QLearningPricingAgent.ACTION_PERCENTS[action];
            long newPrice = Math.round(oldPrice * (1.0 + actionPercent));

            // Minimum 1-coin step so cheap items do not get stuck by rounding.
            if (newPrice == oldPrice && actionPercent != 0.0) {
                newPrice = oldPrice + (actionPercent > 0 ? 1 : -1);
            }
            boolean hitBound = newPrice < ticker.getMinPrice() || newPrice > ticker.getMaxPrice();
            if (newPrice < ticker.getMinPrice()) newPrice = ticker.getMinPrice();
            if (newPrice > ticker.getMaxPrice()) newPrice = ticker.getMaxPrice();

            double percentChange = oldPrice > 0 ? ((double) (newPrice - oldPrice) / oldPrice) * 100.0 : 0.0;
            String trend = newPrice > oldPrice ? "UP" : (newPrice < oldPrice ? "DOWN" : "STABLE");

            aiState.put("trend", trend);
            aiState.put("lastImbalance", imbalance);
            aiState.put("lastPercentChange", percentChange);
            aiState.put("lastSupply", supply);
            aiState.put("lastDemand", demand);
            aiState.put("lastTickTime", now.toString());
            aiState.put("totalTicks", totalTicks + 1);
            // Persist Q-table and the transition to be scored on the next tick.
            aiState.put("qTable", agent.toMap());
            aiState.put("prevState", state);
            aiState.put("prevAction", action);
            aiState.put("prevImbalance", imbalance);
            aiState.put("prevVolume", supply + demand);
            aiState.put("prevPercentChange", percentChange);
            aiState.put("prevHitBound", hitBound);
            aiState.put("epsilon", QLearningPricingAgent.epsilonForTick(totalTicks));
            if (lastReward != null) aiState.put("lastReward", lastReward);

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
