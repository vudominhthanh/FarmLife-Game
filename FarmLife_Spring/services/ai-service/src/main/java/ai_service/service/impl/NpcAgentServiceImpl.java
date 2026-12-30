package ai_service.service.impl;

import ai_service.config.AiProperties;
import ai_service.dto.NpcTalkRequest;
import ai_service.dto.NpcTalkResponse;
import ai_service.entity.KnowledgeChunk;
import ai_service.entity.NpcAgent;
import ai_service.entity.NpcPlayerMemory;
import ai_service.entity.enums.FsmState;
import ai_service.entity.enums.LlmPurpose;
import ai_service.entity.enums.LlmStatus;
import ai_service.entity.enums.NpcRole;
import ai_service.entity.enums.Relationship;
import ai_service.repository.NpcAgentRepository;
import ai_service.repository.NpcPlayerMemoryRepository;
import ai_service.service.AiOutboxService;
import ai_service.service.EmbeddingSupportService;
import ai_service.service.NpcAgentService;
import ai_service.service.RagKnowledgeService;
import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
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
import java.util.*;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;

@Service
@RequiredArgsConstructor
@Slf4j
public class NpcAgentServiceImpl implements NpcAgentService {

    private static final int MAX_MEMORY_CHARS = 650;
    private final ExecutorService llmExecutor = Executors.newVirtualThreadPerTaskExecutor();

    private final AiProperties aiProperties;
    private final NpcAgentRepository npcAgentRepository;
    private final NpcPlayerMemoryRepository memoryRepository;
    private final AiOutboxService outboxService;
    private final RagKnowledgeService ragKnowledgeService;
    private final EmbeddingSupportService embeddingSupportService;
    private final LlmAuditSupport llmAuditSupport;

    @Autowired(required = false)
    private ChatModel chatModel;

    @Override
    @Transactional
    public NpcTalkResponse talkToNpc(UUID playerId, String npcCode, NpcTalkRequest request) {
        String normalizedCode = normalizeNpcCode(npcCode);
        NpcAgent npc = npcAgentRepository.findByNpcCode(normalizedCode)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "NPC not found: " + npcCode));

        NpcPlayerMemory memory = memoryRepository.findByNpcCodeAndPlayerId(normalizedCode, playerId)
                .orElseGet(() -> NpcPlayerMemory.builder()
                        .npcCode(normalizedCode)
                        .playerId(playerId)
                        .affectionScore(0)
                        .relationship(Relationship.STRANGER)
                        .memorySummary("Mới gặp gỡ lần đầu tại thung lũng FarmLife.")
                        .summaryUpdatedAt(Instant.now())
                        .lastInteracted(Instant.now())
                        .version(0L)
                        .build());

        List<KnowledgeChunk> ragChunks = ragKnowledgeService.retrieveRelevantChunks(request.message(), null, 2);
        String ragContext = buildRagSnippet(ragChunks);

        String prompt = String.format("""
                %s
                Thông tin nhân vật: Vai trò=%s, Vị trí=%s, Trạng thái=%s, Món thích=%s, Món ghét=%s.

                Ký ức của bạn về người chơi này:
                %s
                Mức độ thân thiết: %d/1000 (%s).

                Kiến thức thế giới FarmLife liên quan (chỉ dùng nếu người chơi hỏi về cơ chế game):
                %s
        
                Người chơi nói: "%s"
                Hãy trả lời bằng tiếng Việt đúng tính cách của bạn, tự nhiên, ngắn gọn tối đa 3 câu.
                Nếu phần kiến thức ở trên ghi "(Không có dữ liệu cẩm nang bổ sung)" và người chơi hỏi về cơ chế, số liệu hoặc tính năng của game, hãy nói rõ bạn chưa thấy thông tin đó trong cẩm nang, tuyệt đối không tự bịa số liệu hay tính năng. Chào hỏi và trò chuyện tính cách thì vẫn trả lời bình thường.
                """,
                npc.getPersonaPrompt(),
                npc.getRole().name(),
                npc.getCurrentMapCode(),
                npc.getFsmState().name(),
                npc.getFavoriteItems(),
                npc.getDislikedItems(),
                memory.getMemorySummary(),
                memory.getAffectionScore(),
                memory.getRelationship().name(),
                ragContext,
                request.message().trim());

        String modelName = resolveChatModel(npc);
        long startTime = System.currentTimeMillis();
        String reply;
        ChatResponse response = null;
        LlmStatus status = LlmStatus.SUCCESS;
        String errorMessage = null;

        if (chatModel != null) {
            try {
                OllamaChatOptions options = OllamaChatOptions.builder()
                        .model(modelName)
                        .temperature(0.5)
                        .build();
                response = CompletableFuture
                        .supplyAsync(() -> chatModel.call(new Prompt(prompt, options)), llmExecutor)
                        .orTimeout(Math.max(1000L, aiProperties.getRag().getChatTimeoutMs()), TimeUnit.MILLISECONDS)
                        .join();
                String rawText = response != null && response.getResult() != null
                        ? response.getResult().getOutput().getText()
                        : null;
                reply = llmAuditSupport.cleanModelOutput(rawText);
                if (reply.isBlank()) {
                    status = LlmStatus.FAILED;
                    errorMessage = "Empty NPC response from model";
                    reply = buildFallbackReply(npc, ragChunks);
                }
            } catch (Exception ex) {
                status = llmAuditSupport.classifyFailure(ex);
                errorMessage = ex.getMessage();
                log.warn("LLM chat with NPC {} failed ({}): {}", normalizedCode, status, errorMessage);
                reply = buildFallbackReply(npc, ragChunks);
            }
        } else {
            status = LlmStatus.FAILED;
            errorMessage = "ChatModel bean is unavailable";
            reply = buildFallbackReply(npc, ragChunks);
        }

        long latencyMs = System.currentTimeMillis() - startTime;

        // Update Affection, Relationship & Rolling Episodic Memory
        int newAffection = Math.min(1000, memory.getAffectionScore() + 1);
        memory.setAffectionScore(newAffection);
        memory.setRelationship(resolveRelationship(newAffection));
        memory.setLastInteracted(Instant.now());
        String updatedSummary = appendMemoryTurn(memory.getMemorySummary(), request.message(), reply);
        memory.setMemorySummary(updatedSummary);
        memory.setSummaryUpdatedAt(Instant.now());
        memory = memoryRepository.saveAndFlush(memory);

        final UUID memoryId = memory.getMemoryId();
        embeddingSupportService.embedDocumentAsVectorLiteral(updatedSummary)
                .ifPresent(vectorLiteral -> memoryRepository.updateEmbeddingNative(memoryId, vectorLiteral));

        // Transition FSM when IDLE
        FsmState oldState = npc.getFsmState();
        if (oldState == FsmState.IDLE && npc.getRole() != NpcRole.MERCHANT) {
            FsmState targetState = npc.getRole() == NpcRole.MERCHANT ? FsmState.TRADING : FsmState.WORKING;
            npc.setFsmState(targetState);
            npc.setLastStateChangeAt(Instant.now());
            npcAgentRepository.save(npc);

            Map<String, Object> statePayload = new HashMap<>();
            statePayload.put("eventId", UUID.randomUUID().toString());
            statePayload.put("npcCode", normalizedCode);
            statePayload.put("oldState", oldState.name());
            statePayload.put("newState", targetState.name());
            statePayload.put("mapCode", npc.getCurrentMapCode());
            statePayload.put("coordX", npc.getCoordX());
            statePayload.put("coordY", npc.getCoordY());
            statePayload.put("changedAt", Instant.now().toString());

            outboxService.enqueue("NPC", normalizedCode, "npc-state-changed.v1", statePayload);
        }

        llmAuditSupport.recordChatCall(
                playerId,
                LlmPurpose.NPC_DIALOGUE,
                modelName,
                prompt,
                response,
                reply,
                latencyMs,
                status,
                errorMessage
        );

        return new NpcTalkResponse(
                npc.getNpcCode(),
                npc.getDisplayName(),
                reply,
                npc.getFsmState(),
                memory.getAffectionScore(),
                memory.getRelationship()
        );
    }

    private String normalizeNpcCode(String rawCode) {
        if (rawCode == null) return "npc_mayor_elder";
        String trimmed = rawCode.trim();
        if ("mayor_thomas".equalsIgnoreCase(trimmed) || "elder_thomas".equalsIgnoreCase(trimmed)) {
            return "npc_mayor_elder";
        }
        return trimmed;
    }

    private String resolveChatModel(NpcAgent npc) {
        String configured = aiProperties.getChatModel();
        String npcModel = npc.getLlmModel();
        if (npcModel == null || npcModel.isBlank() || "qwen2.5:7b".equals(npcModel)) {
            return configured;
        }
        return npcModel;
    }

    private Relationship resolveRelationship(int affection) {
        if (affection >= 500) return Relationship.CLOSE_FRIEND;
        if (affection >= 200) return Relationship.FRIEND;
        if (affection >= 50) return Relationship.ACQUAINTANCE;
        return Relationship.STRANGER;
    }

    private String buildRagSnippet(List<KnowledgeChunk> chunks) {
        if (chunks == null || chunks.isEmpty()) {
            return "(Không có dữ liệu cẩm nang bổ sung)";
        }
        StringBuilder sb = new StringBuilder();
        for (KnowledgeChunk c : chunks) {
            sb.append("- ").append(c.getTitle()).append(": ").append(c.getContent()).append('\n');
        }
        return sb.toString();
    }

    private String appendMemoryTurn(String currentSummary, String playerMsg, String npcReply) {
        String cleanPlayer = compactText(playerMsg, 90);
        String cleanReply = compactText(npcReply, 110);
        String turnEntry = "Người chơi hỏi: \"" + cleanPlayer + "\" -> Đã đáp: \"" + cleanReply + "\"";

        if (currentSummary == null || currentSummary.isBlank()
                || currentSummary.startsWith("Mới gặp gỡ lần đầu")
                || currentSummary.startsWith("Mới chuyển đến nông trại")) {
            return turnEntry;
        }
        String combined = currentSummary + " | " + turnEntry;
        if (combined.length() <= MAX_MEMORY_CHARS) {
            return combined;
        }
        // Keep newest turns within MAX_MEMORY_CHARS
        String[] parts = combined.split("\\s*\\|\\s*");
        StringBuilder trimmed = new StringBuilder();
        for (int i = parts.length - 1; i >= 0; i--) {
            String candidate = trimmed.isEmpty() ? parts[i] : parts[i] + " | " + trimmed;
            if (candidate.length() > MAX_MEMORY_CHARS && !trimmed.isEmpty()) {
                break;
            }
            trimmed = new StringBuilder(candidate);
        }
        return trimmed.toString();
    }

    private String compactText(String text, int maxLen) {
        if (text == null) return "";
        String singleLine = text.replaceAll("\\s+", " ").trim();
        return singleLine.length() <= maxLen ? singleLine : singleLine.substring(0, maxLen) + "...";
    }

    private String buildFallbackReply(NpcAgent npc, List<KnowledgeChunk> ragChunks) {
        if (ragChunks != null && !ragChunks.isEmpty()) {
            return "Chào bạn! Theo kinh nghiệm ở nông trại: " + compactText(ragChunks.getFirst().getContent(), 220);
        }
        return switch (npc.getRole()) {
            case MERCHANT -> "Chào bạn! Hôm nay cửa hàng có nhiều hạt giống tốt lắm, chúc bạn vụ mùa bội thu!";
            case ARTISAN -> "Công cụ tốt thì làm việc mới bền. Cần chế tạo gì cứ ghé xưởng rèn.";
            default -> "Chào bạn! Chúc nông trại của bạn hôm nay phát triển thật tốt nhé!";
        };
    }
}
