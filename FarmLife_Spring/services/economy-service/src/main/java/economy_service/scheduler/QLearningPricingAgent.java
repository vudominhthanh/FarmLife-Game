package economy_service.scheduler;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Random;

/**
 * Tabular Q-Learning agent for market pricing (Sutton & Barto, ch. 6).
 *
 * State:  imbalance level (5) x price position inside [minPrice, maxPrice] (3) = 15 states.
 * Action: one of 5 price adjustments: -2%, -1%, 0%, +1%, +2%.
 * Reward: measured on the NEXT tick from real supply/demand of the period that
 *         followed the action (see {@link #reward}).
 * Update: Q(s,a) <- Q(s,a) + alpha * [ r + gamma * max_a' Q(s',a') - Q(s,a) ].
 * Policy: epsilon-greedy, epsilon decays with the number of ticks already run.
 *
 * The Q-table is persisted inside MarketTicker.aiState (JSONB) as
 * "qTable": { "s{state}a{action}": value }, so no schema migration is needed.
 */
public class QLearningPricingAgent {

    public static final int IMBALANCE_LEVELS = 5;
    public static final int PRICE_POSITIONS = 3;
    public static final int STATE_COUNT = IMBALANCE_LEVELS * PRICE_POSITIONS;
    public static final double[] ACTION_PERCENTS = {-0.02, -0.01, 0.0, 0.01, 0.02};
    public static final int ACTION_COUNT = ACTION_PERCENTS.length;

    public static final double ALPHA = 0.10;   // learning rate
    public static final double GAMMA = 0.90;   // discount factor
    public static final double EPSILON_START = 0.30;
    public static final double EPSILON_MIN = 0.05;
    public static final double EPSILON_DECAY_TICKS = 200.0;

    private final double[][] q = new double[STATE_COUNT][ACTION_COUNT];
    private final Random random;

    public QLearningPricingAgent(Map<String, Object> aiState, Random random) {
        this.random = random != null ? random : new Random();
        loadFrom(aiState);
    }

    /** imbalance in (-1, 1): >0 demand exceeds supply, <0 supply exceeds demand. */
    public static int imbalanceLevel(double imbalance) {
        if (imbalance <= -0.40) return 0;  // supply >> demand
        if (imbalance <= -0.10) return 1;  // supply > demand
        if (imbalance < 0.10) return 2;    // balanced
        if (imbalance < 0.40) return 3;    // demand > supply
        return 4;                          // demand >> supply
    }

    public static int pricePosition(long price, long minPrice, long maxPrice) {
        if (maxPrice <= minPrice) return 1;
        double ratio = (double) (price - minPrice) / (double) (maxPrice - minPrice);
        if (ratio < 1.0 / 3.0) return 0;
        if (ratio < 2.0 / 3.0) return 1;
        return 2;
    }

    public static int stateOf(double imbalance, long price, long minPrice, long maxPrice) {
        return imbalanceLevel(imbalance) * PRICE_POSITIONS + pricePosition(price, minPrice, maxPrice);
    }

    public static double epsilonForTick(long totalTicks) {
        double eps = EPSILON_START * Math.exp(-totalTicks / EPSILON_DECAY_TICKS);
        return Math.max(EPSILON_MIN, eps);
    }

    /** Epsilon-greedy action selection. */
    public int chooseAction(int state, long totalTicks) {
        if (random.nextDouble() < epsilonForTick(totalTicks)) {
            return random.nextInt(ACTION_COUNT);
        }
        return bestAction(state);
    }

    public int bestAction(int state) {
        int best = 0;
        for (int a = 1; a < ACTION_COUNT; a++) {
            if (q[state][a] > q[state][best]) best = a;
        }
        return best;
    }

    /**
     * Reward of the previous action, observed one tick later.
     * Rewards shrinking |imbalance| and keeping trade volume alive;
     * penalises price shocks and hitting the min/max bounds.
     */
    public static double reward(double prevImbalance, double newImbalance,
                                long volume, long prevVolume,
                                double percentChange, boolean hitBound) {
        double balanceGain = Math.abs(prevImbalance) - Math.abs(newImbalance); // [-1, 1]
        // Only penalise a collapse of trade volume; never reward raw volume,
        // otherwise the agent learns to crash the price just to sell more.
        double volumeTerm = (prevVolume > 0 && volume < 0.3 * prevVolume) ? -1.0 : 0.0;
        double shockPenalty = Math.min(1.0, Math.abs(percentChange) / 5.0);
        double boundPenalty = hitBound ? 0.5 : 0.0;
        return 3.0 * balanceGain - 2.0 * Math.abs(newImbalance) + 0.5 * volumeTerm - 0.5 * shockPenalty - boundPenalty;
    }

    /** One Q-Learning update; returns the new Q(s,a) value. */
    public double update(int state, int action, double reward, int nextState) {
        double maxNext = q[nextState][bestAction(nextState)];
        double tdTarget = reward + GAMMA * maxNext;
        q[state][action] += ALPHA * (tdTarget - q[state][action]);
        return q[state][action];
    }

    public double qValue(int state, int action) {
        return q[state][action];
    }

    /** Serialise non-zero Q entries for MarketTicker.aiState JSONB. */
    public Map<String, Object> toMap() {
        Map<String, Object> map = new LinkedHashMap<>();
        for (int s = 0; s < STATE_COUNT; s++) {
            for (int a = 0; a < ACTION_COUNT; a++) {
                if (q[s][a] != 0.0) {
                    map.put("s" + s + "a" + a, q[s][a]);
                }
            }
        }
        return map;
    }

    @SuppressWarnings("unchecked")
    private void loadFrom(Map<String, Object> aiState) {
        if (aiState == null) return;
        Object raw = aiState.get("qTable");
        if (!(raw instanceof Map<?, ?> table)) return;
        for (Map.Entry<?, ?> e : table.entrySet()) {
            String key = String.valueOf(e.getKey());
            if (!(e.getValue() instanceof Number n)) continue;
            int aIdx = key.indexOf('a');
            if (!key.startsWith("s") || aIdx < 2) continue;
            try {
                int s = Integer.parseInt(key.substring(1, aIdx));
                int a = Integer.parseInt(key.substring(aIdx + 1));
                if (s >= 0 && s < STATE_COUNT && a >= 0 && a < ACTION_COUNT) {
                    q[s][a] = n.doubleValue();
                }
            } catch (NumberFormatException ignored) {
                // skip malformed entries, table relearns from zero
            }
        }
    }

    /** Human-readable policy snapshot for logs/report evidence. */
    public List<String> policySummary() {
        List<String> lines = new ArrayList<>();
        for (int s = 0; s < STATE_COUNT; s++) {
            lines.add("state=" + s + " bestAction=" + ACTION_PERCENTS[bestAction(s)] * 100 + "%");
        }
        return lines;
    }
}
