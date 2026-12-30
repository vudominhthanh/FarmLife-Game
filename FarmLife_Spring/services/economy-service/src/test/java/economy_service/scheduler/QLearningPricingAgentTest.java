package economy_service.scheduler;

import org.junit.jupiter.api.Test;

import java.util.HashMap;
import java.util.Map;
import java.util.Random;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.within;

class QLearningPricingAgentTest {

    @Test
    void stateDiscretisationCoversImbalanceAndPricePosition() {
        // demand >> supply, mid price -> level 4, position 1 -> state 13
        assertThat(QLearningPricingAgent.stateOf(0.8, 100, 50, 150)).isEqualTo(13);
        // supply >> demand, low price -> level 0, position 0 -> state 0
        assertThat(QLearningPricingAgent.stateOf(-0.8, 60, 50, 150)).isEqualTo(0);
        // balanced, high price -> level 2, position 2 -> state 8
        assertThat(QLearningPricingAgent.stateOf(0.0, 140, 50, 150)).isEqualTo(8);
    }

    @Test
    void qUpdateFollowsBellmanEquation() {
        QLearningPricingAgent agent = new QLearningPricingAgent(null, new Random(1));
        int s = 13, a = 4, next = 8;
        double updated = agent.update(s, a, 2.0, next);
        // Q=0, maxQ(next)=0 -> Q += 0.1 * (2.0 + 0.9*0 - 0) = 0.2
        assertThat(updated).isCloseTo(0.2, within(1e-9));
        // second update bootstraps from the learned value of the next state
        agent.update(next, 2, 1.0, next);
        double again = agent.update(s, a, 2.0, next);
        assertThat(again).isGreaterThan(0.2);
    }

    @Test
    void rewardPrefersBalancingWithVolumeAlive() {
        double good = QLearningPricingAgent.reward(0.8, 0.1, 100, 100, 2.0, false);
        double bad = QLearningPricingAgent.reward(0.8, 0.9, 0, 100, 2.0, true);
        assertThat(good).isGreaterThan(0);
        assertThat(bad).isLessThan(0);
    }

    @Test
    void qTableRoundTripsThroughAiStateMap() {
        QLearningPricingAgent agent = new QLearningPricingAgent(null, new Random(2));
        agent.update(13, 4, 2.0, 8);
        Map<String, Object> aiState = new HashMap<>();
        aiState.put("qTable", agent.toMap());

        QLearningPricingAgent restored = new QLearningPricingAgent(aiState, new Random(3));
        assertThat(restored.qValue(13, 4)).isCloseTo(agent.qValue(13, 4), within(1e-9));
        assertThat(restored.bestAction(13)).isEqualTo(4);
    }

    @Test
    void epsilonDecaysButNeverBelowFloor() {
        assertThat(QLearningPricingAgent.epsilonForTick(0)).isCloseTo(0.30, within(1e-9));
        assertThat(QLearningPricingAgent.epsilonForTick(200)).isLessThan(0.30);
        assertThat(QLearningPricingAgent.epsilonForTick(100_000)).isCloseTo(0.05, within(1e-9));
    }

    /**
     * Simulated market: demand falls as price rises above the fair price and
     * supply rises; the agent must learn to raise price under excess demand
     * and lower it under excess supply, and average |imbalance| must shrink.
     */
    @Test
    void agentLearnsBalancingPolicyInSimulatedMarket() {
        Random rng = new Random(42);
        QLearningPricingAgent agent = new QLearningPricingAgent(null, rng);
        long min = 50, max = 200, fair = 100;
        long price = 70; // start below fair price -> excess demand
        double prevImbalance = 0, prevPercent = 0;
        long prevVolume = 0;
        int prevState = -1, prevAction = -1;
        double firstHalf = 0, secondHalf = 0;
        int ticks = 3000;

        for (int t = 0; t < ticks; t++) {
            double ratio = (double) price / fair;
            long demand = Math.max(0, Math.round(100 / ratio + rng.nextGaussian() * 8));
            long supply = Math.max(0, Math.round(100 * ratio + rng.nextGaussian() * 8));
            double imbalance = (double) (demand - supply) / (demand + supply + 1);
            if (t < ticks / 2) firstHalf += Math.abs(imbalance); else secondHalf += Math.abs(imbalance);

            int state = QLearningPricingAgent.stateOf(imbalance, price, min, max);
            if (prevState >= 0) {
                double r = QLearningPricingAgent.reward(prevImbalance, imbalance,
                        supply + demand, prevVolume, prevPercent, false);
                agent.update(prevState, prevAction, r, state);
            }
            int action = agent.chooseAction(state, t);
            long newPrice = Math.round(price * (1 + QLearningPricingAgent.ACTION_PERCENTS[action]));
            if (newPrice == price && QLearningPricingAgent.ACTION_PERCENTS[action] != 0) {
                newPrice = price + (QLearningPricingAgent.ACTION_PERCENTS[action] > 0 ? 1 : -1);
            }
            newPrice = Math.max(min, Math.min(max, newPrice));
            prevPercent = price > 0 ? (newPrice - price) * 100.0 / price : 0;
            prevImbalance = imbalance;
            prevVolume = supply + demand;
            prevState = state;
            prevAction = action;
            price = newPrice;
        }

        assertThat(secondHalf).isLessThan(firstHalf);
        // price converges near the fair price instead of crashing to the floor
        assertThat(price).isBetween(80L, 120L);
        assertThat(agent.toMap()).isNotEmpty();
    }
}
