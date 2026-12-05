package ai_service.service.impl;

import ai_service.config.AiProperties;
import ai_service.entity.enums.LlmPurpose;
import ai_service.entity.enums.LlmStatus;
import ai_service.service.AiOutboxService;
import ai_service.service.MarketRumorService;
import commonlib.contracts.MarketPriceTickEvent;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.ai.chat.model.ChatModel;
import org.springframework.ai.chat.model.ChatResponse;
import org.springframework.ai.chat.prompt.Prompt;
import org.springframework.ai.ollama.api.OllamaChatOptions;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.util.HashMap;
import java.util.Map;
import java.util.UUID;

@Service
@RequiredArgsConstructor
@Slf4j
public class MarketRumorServiceImpl implements MarketRumorService {

    private final AiProperties aiProperties;
    private final AiOutboxService outboxService;
    private final LlmAuditSupport llmAuditSupport;

    @Autowired(required = false)
    private ChatModel chatModel;

    @Override
    @Transactional
    public void evaluateAndPublishRumor(MarketPriceTickEvent event) {
        if (event == null || event.itemCode() == null) return;
        double minPct = aiProperties.getMarketRumor().getMinPercentChange();
        if (Math.abs(event.percentChange()) < minPct) {
            return;
        }

        String trend = event.percentChange() >= 0 ? "UP" : "DOWN";
        String severity = Math.abs(event.percentChange()) >= 12.0 ? "HIGH" : "MEDIUM";

        String prompt = String.format("""
                Bạn là Thương Nhân Lily trong game FarmLife.
                Giá vật phẩm "%s" vừa biến động %.1f%% (từ %d lên %d Coins; cung 24h=%d, cầu 24h=%d).
                Hãy viết 1 câu tin đồn thị trường ngắn gọn, tự nhiên bằng tiếng Việt (tối đa 25 từ) để thông báo cho người chơi.
                """,
                event.itemCode(),
                event.percentChange(),
                event.oldPrice(),
                event.newPrice(),
                event.supplyVolume24h(),
                event.demandVolume24h());

        String modelName = aiProperties.getChatModel();
        long startMs = System.currentTimeMillis();
        ChatResponse response = null;
        LlmStatus status = LlmStatus.SUCCESS;
        String errorMessage = null;
        String rumorText;

        if (chatModel != null) {
            try {
                OllamaChatOptions options = OllamaChatOptions.builder()
                        .model(modelName)
                        .temperature(0.4)
                        .build();
                response = chatModel.call(new Prompt(prompt, options));
                String raw = response != null && response.getResult() != null
                        ? response.getResult().getOutput().getText()
                        : null;
                rumorText = llmAuditSupport.cleanModelOutput(raw);
                if (rumorText.isBlank()) {
                    status = LlmStatus.FAILED;
                    errorMessage = "Empty market rumor from model";
                    rumorText = fallbackRumor(event, trend);
                }
            } catch (Exception ex) {
                status = llmAuditSupport.classifyFailure(ex);
                errorMessage = ex.getMessage();
                rumorText = fallbackRumor(event, trend);
            }
        } else {
            status = LlmStatus.FAILED;
            errorMessage = "ChatModel bean is unavailable";
            rumorText = fallbackRumor(event, trend);
        }

        long latencyMs = System.currentTimeMillis() - startMs;
        llmAuditSupport.recordChatCall(
                null,
                LlmPurpose.NPC_DIALOGUE,
                modelName,
                prompt,
                response,
                rumorText,
                latencyMs,
                status,
                errorMessage
        );

        Map<String, Object> payload = new HashMap<>();
        payload.put("eventId", UUID.randomUUID().toString());
        payload.put("itemCode", event.itemCode());
        payload.put("rumorText", rumorText);
        payload.put("severity", severity);
        payload.put("priceTrend", trend);
        payload.put("publishedAt", Instant.now().toString());

        outboxService.enqueue("MARKET_RUMOR", event.itemCode(), "market-rumor-published.v1", payload);
        log.info("Published market rumor for {} ({} {}%)", event.itemCode(), trend, String.format("%.1f", event.percentChange()));
    }

    private String fallbackRumor(MarketPriceTickEvent event, String trend) {
        if ("UP".equals(trend)) {
            return String.format("Tin thị trường: %s đang tăng giá %.1f%% lên %d Coins do nhu cầu tăng cao!",
                    event.itemCode(), event.percentChange(), event.newPrice());
        }
        return String.format("Tin thị trường: %s đang giảm giá %.1f%% còn %d Coins, cơ hội tốt để thu gom!",
                event.itemCode(), Math.abs(event.percentChange()), event.newPrice());
    }
}
