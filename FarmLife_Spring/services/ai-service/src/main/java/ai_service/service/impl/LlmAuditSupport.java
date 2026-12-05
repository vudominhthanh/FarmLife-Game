package ai_service.service.impl;

import ai_service.entity.LlmCallLog;
import ai_service.entity.enums.LlmPurpose;
import ai_service.entity.enums.LlmStatus;
import ai_service.entity.enums.ServiceContext;
import ai_service.repository.LlmCallLogRepository;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.ai.chat.metadata.Usage;
import org.springframework.ai.chat.model.ChatResponse;
import org.springframework.stereotype.Component;

import java.math.BigDecimal;
import java.net.SocketTimeoutException;
import java.time.Instant;
import java.util.UUID;
import java.util.concurrent.TimeoutException;
import java.util.regex.Pattern;

@Component
@RequiredArgsConstructor
@Slf4j
public class LlmAuditSupport {

    private static final Pattern THINK_BLOCK = Pattern.compile("(?s)<think>.*?</think>");
    private final LlmCallLogRepository llmCallLogRepository;

    public String cleanModelOutput(String raw) {
        if (raw == null) return "";
        String cleaned = THINK_BLOCK.matcher(raw).replaceAll("").trim();
        return cleaned.isBlank() ? raw.trim() : cleaned;
    }

    public LlmStatus classifyFailure(Throwable ex) {
        Throwable cur = ex;
        while (cur != null) {
            if (cur instanceof TimeoutException || cur instanceof SocketTimeoutException) {
                return LlmStatus.TIMEOUT;
            }
            String msg = cur.getMessage();
            if (msg != null) {
                String low = msg.toLowerCase();
                if (low.contains("timed out") || low.contains("timeout")) {
                    return LlmStatus.TIMEOUT;
                }
                if (low.contains("429") || low.contains("rate limit")) {
                    return LlmStatus.RATE_LIMITED;
                }
            }
            cur = cur.getCause();
        }
        return LlmStatus.FAILED;
    }

    public void recordChatCall(
            UUID playerId,
            LlmPurpose purpose,
            String model,
            String promptText,
            ChatResponse response,
            String fallbackText,
            long latencyMs,
            LlmStatus status,
            String errorMessage
    ) {
        int promptTokens = estimateTokens(promptText);
        int completionTokens = estimateTokens(fallbackText);
        int totalTokens = promptTokens + completionTokens;

        if (response != null && response.getMetadata() != null) {
            Usage usage = response.getMetadata().getUsage();
            if (usage != null) {
                if (usage.getPromptTokens() != null && usage.getPromptTokens() > 0) {
                    promptTokens = usage.getPromptTokens();
                }
                if (usage.getCompletionTokens() != null && usage.getCompletionTokens() > 0) {
                    completionTokens = usage.getCompletionTokens();
                }
                if (usage.getTotalTokens() != null && usage.getTotalTokens() > 0) {
                    totalTokens = usage.getTotalTokens();
                } else {
                    totalTokens = promptTokens + completionTokens;
                }
            }
        }

        saveLog(playerId, purpose, model, promptTokens, completionTokens, totalTokens, latencyMs, status, errorMessage);
    }

    public void saveLog(
            UUID playerId,
            LlmPurpose purpose,
            String model,
            int promptTokens,
            int completionTokens,
            int totalTokens,
            long latencyMs,
            LlmStatus status,
            String errorMessage
    ) {
        try {
            String safeModel = (model == null || model.isBlank()) ? "unknown" : model;
            if (safeModel.length() > 50) safeModel = safeModel.substring(0, 50);

            LlmCallLog entry = LlmCallLog.builder()
                    .callId(UUID.randomUUID())
                    .occurredAt(Instant.now())
                    .playerId(playerId)
                    .serviceContext(ServiceContext.AI)
                    .purpose(purpose)
                    .model(safeModel)
                    .promptTokens(Math.max(0, promptTokens))
                    .completionTokens(Math.max(0, completionTokens))
                    .totalTokens(Math.max(0, totalTokens))
                    .costUsd(BigDecimal.ZERO)
                    .latencyMs((int) Math.max(0L, latencyMs))
                    .status(status)
                    .errorMessage(errorMessage)
                    .build();
            llmCallLogRepository.save(entry);
        } catch (Exception ex) {
            log.warn("Failed to persist LlmCallLog: {}", ex.getMessage());
        }
    }

    public int estimateTokens(String text) {
        if (text == null || text.isBlank()) return 0;
        return Math.max(1, text.length() / 4);
    }
}
