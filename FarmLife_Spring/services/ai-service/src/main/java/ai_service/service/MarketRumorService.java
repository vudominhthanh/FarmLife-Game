package ai_service.service;

import commonlib.contracts.MarketPriceTickEvent;

public interface MarketRumorService {
    void evaluateAndPublishRumor(MarketPriceTickEvent event);
}
