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
import java.text.Normalizer;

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
        String smallTalk = smallTalkAnswer(request.question());
        if (smallTalk != null) {
            return new AskGuideResponse(request.question(), smallTalk, List.of());
        }
        ragIngestionService.ensureKnowledgeEmbeddedIfNeeded();

        int topK = Math.max(1, aiProperties.getRag().getTopK());
        List<KnowledgeChunk> relevantChunks = retrieveRelevantChunks(request.question(), request.category(), topK);

        if (relevantChunks.isEmpty()) {
            String answer = answerWithGeneralModel(request.question());
            boolean abstained = ABSTAIN_ANSWER.equals(answer);
            llmAuditSupport.recordChatCall(
                    playerId,
                    LlmPurpose.RAG_GUIDE,
                    aiProperties.getChatModel(),
                    "RAG_NO_CHUNK_GENERAL: " + request.question().trim(),
                    null,
                    answer,
                    System.currentTimeMillis() - startTime,
                    abstained ? LlmStatus.GUARDRAIL_BLOCKED : LlmStatus.SUCCESS,
                    abstained ? "No relevant RAG chunk and general model unavailable" : null
            );
            return new AskGuideResponse(request.question(), answer, List.of());
        }

        StringBuilder contextBuilder = new StringBuilder();
        List<String> titles = new ArrayList<>();
        for (KnowledgeChunk chunk : relevantChunks) {
            titles.add(chunk.getTitle());
            contextBuilder.append("### ").append(chunk.getTitle()).append("\n")
                    .append(chunk.getContent()).append("\n\n");
        }

        String promptText = String.format("""
                Bạn là Cẩm nang Nông dân AI của game FarmLife. Trả lời bằng tiếng Việt ngắn gọn, rõ ràng, thân thiện, tối đa 5 câu, diễn đạt lại tự nhiên chứ không chép nguyên văn tài liệu.
                Quy tắc:
                - Mọi thông tin về cơ chế game, giá cả, phím tắt, công thức, thời gian phải lấy từ tài liệu cẩm nang dưới đây. Không bịa thêm số liệu hay tính năng.
                - Được suy luận bước tiếp theo từ tài liệu (ví dụ gợi ý nên làm gì trước) và được thêm một mẹo nông nghiệp chung nếu hữu ích, nhưng phải ghi rõ đó là mẹo chung.
                - Nếu tài liệu chỉ trả lời được một phần câu hỏi, hãy trả lời phần có thông tin trước, rồi nói rõ chi tiết còn lại chưa có trong cẩm nang. Đừng từ chối toàn bộ.
                - Nếu tài liệu nói tính năng chưa có trong bản hiện tại, trả lời rõ là chưa có.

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
                        .temperature(0.45)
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

        Map<UUID, KnowledgeChunk> merged = new LinkedHashMap<>();
        Optional<String> vectorOpt = embeddingSupportService.embedQueryAsVectorLiteral(query);
        if (vectorOpt.isPresent()) {
            String vectorLiteral = vectorOpt.get();
            List<KnowledgeChunk> vectorHits = normalizedCategory != null
                    ? knowledgeChunkRepository.findSimilarChunksByCategoryWithinDistance(
                    normalizedCategory, vectorLiteral, maxDistance, safeLimit)
                    : knowledgeChunkRepository.findSimilarChunksWithinDistance(
                    vectorLiteral, maxDistance, safeLimit);
            vectorHits.forEach(chunk -> merged.putIfAbsent(chunk.getChunkId(), chunk));
        }
        searchByKeywords(normalizedCategory, query, safeLimit)
                .forEach(chunk -> merged.putIfAbsent(chunk.getChunkId(), chunk));
        return merged.values().stream().limit(safeLimit).toList();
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

    private String smallTalkAnswer(String question) {
        if (question == null) return null;
        String normalized = Normalizer.normalize(question, Normalizer.Form.NFD)
                .replaceAll("\\p{M}", "")
                .toLowerCase(Locale.ROOT)
                .replaceAll("[^a-z0-9\\s]", " ")
                .replaceAll("\\s+", " ")
                .trim();
        return switch (normalized) {
            case "hi", "hello", "hey", "alo", "chao", "xin chao", "chao ban" ->
                    "Chào bạn! Mình là Cẩm nang Nông dân AI của FarmLife. Bạn cứ hỏi mình về trồng trọt, chăn nuôi gà/bò, cối xay gió, kho Silo, thương nhân Lily, giá thị trường hay cách kiếm Coins nhé.";
            case "cam on", "thanks", "thank you" ->
                    "Không có gì! Chúc bạn một vụ mùa bội thu. Cần hỏi thêm về nông trại cứ gọi mình.";
            case "tam biet", "bye", "goodbye" ->
                    "Tạm biệt bạn, hẹn gặp lại ở nông trại!";
            case "ban la ai", "ban ten gi", "ban lam duoc gi", "ban co the lam gi" ->
                    "Mình là Cẩm nang Nông dân AI trong FarmLife. Mình hướng dẫn trồng trọt, chăn nuôi, chế biến, kho chứa, mua bán với Lily, hóa đơn dân làng, nhiệm vụ và mẹo kiếm Coins. Bạn muốn hỏi phần nào trước?";
            default -> null;
        };
    }

    private String answerWithGeneralModel(String question) {
        if (chatModel == null) return ABSTAIN_ANSWER;
        String promptText = String.format("""
                Bạn là Cẩm nang Nông dân AI của game nông trại FarmLife, trả lời bằng tiếng Việt thân thiện, tối đa 5 câu.
                Câu hỏi dưới đây không khớp tài liệu cẩm nang của game. Hãy tự phân loại và xử lý đúng một trong hai cách:
                1. Nếu câu hỏi là kiến thức chung ngoài game (nông nghiệp đời thật, đời sống, xã giao, giải thích khái niệm): trả lời bằng kiến thức chung, mở đầu bằng "Ngoài cẩm nang FarmLife, theo kiến thức chung thì...". Không gắn kiến thức chung thành cơ chế của game.
                2. Nếu câu hỏi hỏi cơ chế, giá cả, phím tắt, vật phẩm, NPC hay nhiệm vụ cụ thể của FarmLife: tuyệt đối không bịa. Chỉ nói bạn chưa thấy thông tin đó trong cẩm nang và gợi ý người chơi hỏi về trồng trọt, chăn nuôi, cối xay gió, Silo, thương nhân Lily hoặc giá thị trường.

                CÂU HỎI NGƯỜI CHƠI: %s
                """, question.trim());
        try {
            OllamaChatOptions options = OllamaChatOptions.builder()
                    .model(aiProperties.getChatModel())
                    .temperature(0.6)
                    .build();
            ChatResponse response = CompletableFuture
                    .supplyAsync(() -> chatModel.call(new Prompt(promptText, options)), llmExecutor)
                    .orTimeout(Math.max(1000L, aiProperties.getRag().getChatTimeoutMs()), TimeUnit.MILLISECONDS)
                    .join();
            String rawText = response != null && response.getResult() != null
                    ? response.getResult().getOutput().getText()
                    : null;
            String answer = llmAuditSupport.cleanModelOutput(rawText);
            return answer.isBlank() ? ABSTAIN_ANSWER : answer;
        } catch (Exception ex) {
            log.warn("General model fallback failed: {}", ex.getMessage());
            return ABSTAIN_ANSWER;
        }
    }

    private String buildFallbackAnswer(List<KnowledgeChunk> relevantChunks) {
        if (relevantChunks == null || relevantChunks.isEmpty()) {
            return ABSTAIN_ANSWER;
        }
        KnowledgeChunk first = relevantChunks.getFirst();
        return first.getTitle() + ":\n" + first.getContent();
    }
}
