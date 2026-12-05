package ai_service.service.impl;

import ai_service.config.AiProperties;
import ai_service.dto.AskGuideRequest;
import ai_service.dto.AskGuideResponse;
import ai_service.entity.KnowledgeChunk;
import ai_service.entity.enums.LlmPurpose;
import ai_service.entity.enums.LlmStatus;
import ai_service.repository.KnowledgeChunkRepository;
import ai_service.service.EmbeddingSupportService;
import ai_service.service.RagIngestionService;
import ai_service.service.RagKnowledgeService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.ai.chat.model.ChatModel;
import org.springframework.ai.chat.model.ChatResponse;
import org.springframework.ai.chat.prompt.Prompt;
import org.springframework.ai.ollama.api.OllamaChatOptions;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.*;

@Service
@RequiredArgsConstructor
@Slf4j
public class RagKnowledgeServiceImpl implements RagKnowledgeService {

    private final AiProperties aiProperties;
    private final KnowledgeChunkRepository knowledgeChunkRepository;
    private final EmbeddingSupportService embeddingSupportService;
    private final RagIngestionService ragIngestionService;
    private final LlmAuditSupport llmAuditSupport;

    @Autowired(required = false)
    private ChatModel chatModel;

    @Override
    @Transactional
    public AskGuideResponse askGuide(UUID playerId, AskGuideRequest request) {
        long startTime = System.currentTimeMillis();
        ragIngestionService.ensureKnowledgeEmbeddedIfNeeded();

        int topK = Math.max(1, aiProperties.getRag().getTopK());
        List<KnowledgeChunk> relevantChunks = retrieveRelevantChunks(request.question(), request.category(), topK);

        StringBuilder contextBuilder = new StringBuilder();
        List<String> titles = new ArrayList<>();
        for (KnowledgeChunk chunk : relevantChunks) {
            titles.add(chunk.getTitle());
            contextBuilder.append("### ").append(chunk.getTitle()).append("\n")
                    .append(chunk.getContent()).append("\n\n");
        }

        String promptText = String.format("""
                Bạn là Cẩm nang Nông dân AI của game FarmLife.
                Chỉ sử dụng thông tin có trong các đoạn tài liệu dưới đây để trả lời bằng tiếng Việt ngắn gọn, rõ ràng, thân thiện (tối đa 4 câu).
                Nếu tài liệu không đề cập đến chi tiết được hỏi, hãy nói rõ bạn chưa thấy thông tin đó trong cẩm nang và gợi ý người chơi hỏi về trồng trọt, cối xay gió, kho Silo, năng lượng hoặc chợ.

                TÀI LIỆU CẨM NANG:
                %s
                CÂU HỎI NGƯỜI CHƠI: %s
                """, contextBuilder, request.question().trim());

        String chatModelName = aiProperties.getChatModel();
        String answer;
        ChatResponse response = null;
        LlmStatus status = LlmStatus.SUCCESS;
        String errorMessage = null;

        if (chatModel != null) {
            try {
                OllamaChatOptions options = OllamaChatOptions.builder()
                        .model(chatModelName)
                        .temperature(0.3)
                        .build();
                response = chatModel.call(new Prompt(promptText, options));
                String rawText = response != null && response.getResult() != null
                        ? response.getResult().getOutput().getText()
                        : null;
                answer = llmAuditSupport.cleanModelOutput(rawText);
                if (answer.isBlank()) {
                    status = LlmStatus.FAILED;
                    errorMessage = "Empty response from chat model";
                    answer = buildFallbackAnswer(relevantChunks);
                }
            } catch (Exception ex) {
                status = llmAuditSupport.classifyFailure(ex);
                errorMessage = ex.getMessage();
                log.warn("LLM chat model call failed ({}): {}", status, errorMessage);
                answer = buildFallbackAnswer(relevantChunks);
            }
        } else {
            status = LlmStatus.FAILED;
            errorMessage = "ChatModel bean is unavailable";
            answer = buildFallbackAnswer(relevantChunks);
        }

        long latencyMs = System.currentTimeMillis() - startTime;
        llmAuditSupport.recordChatCall(
                playerId,
                LlmPurpose.RAG_GUIDE,
                chatModelName,
                promptText,
                response,
                answer,
                latencyMs,
                status,
                errorMessage
        );

        return new AskGuideResponse(request.question(), answer, titles);
    }

    @Override
    @Transactional(readOnly = true)
    public List<KnowledgeChunk> retrieveRelevantChunks(String query, String category, int limit) {
        if (query == null || query.isBlank()) {
            return List.of();
        }
        int safeLimit = Math.max(1, limit);
        String normalizedCategory = (category != null && !category.isBlank())
                ? category.trim().toUpperCase(Locale.ROOT)
                : null;
        double maxDistance = aiProperties.getRag().getMaxDistance();

        Optional<String> vectorOpt = embeddingSupportService.embedQueryAsVectorLiteral(query);
        if (vectorOpt.isPresent()) {
            String vectorLiteral = vectorOpt.get();
            List<KnowledgeChunk> matched = normalizedCategory != null
                    ? knowledgeChunkRepository.findSimilarChunksByCategoryWithinDistance(normalizedCategory, vectorLiteral, maxDistance, safeLimit)
                    : knowledgeChunkRepository.findSimilarChunksWithinDistance(vectorLiteral, maxDistance, safeLimit);

            if (!matched.isEmpty()) {
                return matched;
            }
            // If no chunk met strict threshold, return closest vector match(es)
            List<KnowledgeChunk> nearest = normalizedCategory != null
                    ? knowledgeChunkRepository.findSimilarChunksByCategory(normalizedCategory, vectorLiteral, Math.min(2, safeLimit))
                    : knowledgeChunkRepository.findSimilarChunks(vectorLiteral, Math.min(2, safeLimit));
            if (!nearest.isEmpty()) {
                return nearest;
            }
        }

        // Keyword fallback when Ollama embedding is unavailable
        List<KnowledgeChunk> keywordMatches = searchByKeywords(normalizedCategory, query, safeLimit);
        if (!keywordMatches.isEmpty()) {
            return keywordMatches;
        }
        return knowledgeChunkRepository.findAll().stream()
                .filter(c -> normalizedCategory == null || normalizedCategory.equals(c.getDocCategory().name()))
                .limit(safeLimit)
                .toList();
    }

    private List<KnowledgeChunk> searchByKeywords(String category, String query, int limit) {
        String[] tokens = query.toLowerCase(Locale.ROOT)
                .replaceAll("[^\\p{L}\\p{N}\\s]", " ")
                .trim()
                .split("\\s+");

        Map<UUID, KnowledgeChunk> dedup = new LinkedHashMap<>();
        for (String token : tokens) {
            if (token.length() < 3) continue;
            List<KnowledgeChunk> hits = knowledgeChunkRepository.findByKeyword(category, token, limit);
            for (KnowledgeChunk chunk : hits) {
                dedup.putIfAbsent(chunk.getChunkId(), chunk);
                if (dedup.size() >= limit) {
                    return new ArrayList<>(dedup.values());
                }
            }
        }
        return new ArrayList<>(dedup.values());
    }

    private String buildFallbackAnswer(List<KnowledgeChunk> relevantChunks) {
        if (relevantChunks == null || relevantChunks.isEmpty()) {
            return "Hiện trợ lý AI đang tạm bận. Bạn có thể xem mục Cẩm nang về trồng trọt, Cối xay gió, Silo, Năng lượng và Chợ nông sản!";
        }
        KnowledgeChunk first = relevantChunks.getFirst();
        return first.getTitle() + ":\n" + first.getContent();
    }
}
