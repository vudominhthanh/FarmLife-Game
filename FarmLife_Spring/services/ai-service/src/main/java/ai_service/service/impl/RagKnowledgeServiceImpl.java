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
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;

@Service
@RequiredArgsConstructor
@Slf4j
public class RagKnowledgeServiceImpl implements RagKnowledgeService {

    static final String ABSTAIN_ANSWER = "Mình chưa thấy thông tin đó trong cẩm nang FarmLife. Bạn thử hỏi về trồng trọt, nhà kính, chăn nuôi, cối xay gió, Silo/Storage, năng lượng, thương nhân Lily hoặc giá thị trường nhé.";

    private final ExecutorService llmExecutor = Executors.newVirtualThreadPerTaskExecutor();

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

        if (relevantChunks.isEmpty()) {
            llmAuditSupport.recordChatCall(
                    playerId,
                    LlmPurpose.RAG_GUIDE,
                    aiProperties.getChatModel(),
                    "RAG_ABSTAIN: no chunk within maxDistance and no strong keyword match. Question: "
                            + request.question().trim(),
                    null,
                    ABSTAIN_ANSWER,
                    System.currentTimeMillis() - startTime,
                    LlmStatus.GUARDRAIL_BLOCKED,
                    "No relevant RAG chunk"
            );
            return new AskGuideResponse(request.question(), ABSTAIN_ANSWER, List.of());
        }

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
                response = CompletableFuture
                        .supplyAsync(() -> chatModel.call(new Prompt(promptText, options)), llmExecutor)
                        .orTimeout(Math.max(1000L, aiProperties.getRag().getChatTimeoutMs()), TimeUnit.MILLISECONDS)
                        .join();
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
            return normalizedCategory != null
                    ? knowledgeChunkRepository.findSimilarChunksByCategoryWithinDistance(
                    normalizedCategory, vectorLiteral, maxDistance, safeLimit)
                    : knowledgeChunkRepository.findSimilarChunksWithinDistance(
                    vectorLiteral, maxDistance, safeLimit);
        }

        return searchByKeywords(normalizedCategory, query, safeLimit);
    }

    private static final Set<String> KEYWORD_STOP_WORDS = Set.of(
            "cách", "làm", "sao", "thế", "nào", "gì", "của", "trong", "được", "không",
            "cho", "với", "là", "có", "tôi", "bạn", "mình", "game", "farmlife",
            "hỏi", "biết", "muốn", "cần", "phải", "khi", "thì", "và", "hay", "hoặc"
    );

    private List<KnowledgeChunk> searchByKeywords(String category, String query, int limit) {
        List<String> tokens = Arrays.stream(query.toLowerCase(Locale.ROOT)
                        .replaceAll("[^\\p{L}\\p{N}\\s]", " ")
                        .trim()
                        .split("\\s+"))
                .filter(token -> token.length() >= 3)
                .filter(token -> !KEYWORD_STOP_WORDS.contains(token))
                .distinct()
                .toList();
        if (tokens.isEmpty()) {
            return List.of();
        }

        Map<UUID, KnowledgeChunk> chunksById = new LinkedHashMap<>();
        Map<UUID, Integer> scoreById = new HashMap<>();
        Map<UUID, Boolean> titleHitById = new HashMap<>();

        for (String token : tokens) {
            List<KnowledgeChunk> hits = knowledgeChunkRepository.findByKeyword(category, token, Math.max(limit, 10));
            for (KnowledgeChunk chunk : hits) {
                chunksById.putIfAbsent(chunk.getChunkId(), chunk);
                scoreById.merge(chunk.getChunkId(), 1, Integer::sum);
                if (chunk.getTitle() != null
                        && chunk.getTitle().toLowerCase(Locale.ROOT).contains(token)) {
                    titleHitById.put(chunk.getChunkId(), Boolean.TRUE);
                }
            }
        }

        return chunksById.values().stream()
                .filter(chunk -> scoreById.getOrDefault(chunk.getChunkId(), 0) >= 2
                        || Boolean.TRUE.equals(titleHitById.get(chunk.getChunkId())))
                .sorted(Comparator.comparingInt(
                        (KnowledgeChunk chunk) -> scoreById.getOrDefault(chunk.getChunkId(), 0)).reversed())
                .limit(limit)
                .toList();
    }

    private String buildFallbackAnswer(List<KnowledgeChunk> relevantChunks) {
        if (relevantChunks == null || relevantChunks.isEmpty()) {
            return ABSTAIN_ANSWER;
        }
        KnowledgeChunk first = relevantChunks.getFirst();
        return first.getTitle() + ":\n" + first.getContent();
    }
}
