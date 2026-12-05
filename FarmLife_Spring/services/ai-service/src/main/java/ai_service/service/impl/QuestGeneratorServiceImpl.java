package ai_service.service.impl;

import ai_service.config.AiProperties;
import ai_service.dto.GenerateQuestRequest;
import ai_service.dto.GeneratedQuestDto;
import ai_service.dto.PregeneratedQuestResponse;
import ai_service.entity.PregeneratedQuest;
import ai_service.entity.QuestGenerationRule;
import ai_service.entity.enums.LlmPurpose;
import ai_service.entity.enums.LlmStatus;
import ai_service.entity.enums.PregenStatus;
import ai_service.repository.NpcAgentRepository;
import ai_service.repository.PregeneratedQuestRepository;
import ai_service.repository.QuestGenerationRuleRepository;
import ai_service.service.AiOutboxService;
import ai_service.service.QuestGeneratorService;
import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.ai.chat.model.ChatModel;
import org.springframework.ai.chat.model.ChatResponse;
import org.springframework.ai.chat.prompt.Prompt;
import org.springframework.ai.converter.BeanOutputConverter;
import org.springframework.ai.ollama.api.OllamaChatOptions;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.databind.ObjectMapper;

import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.*;

@Service
@RequiredArgsConstructor
@Slf4j
public class QuestGeneratorServiceImpl implements QuestGeneratorService {

    private static final int MAX_DAILY_AI_QUESTS = 3;

    private final AiProperties aiProperties;
    private final QuestGenerationRuleRepository ruleRepository;
    private final PregeneratedQuestRepository pregeneratedQuestRepository;
    private final NpcAgentRepository npcAgentRepository;
    private final AiOutboxService outboxService;
    private final LlmAuditSupport llmAuditSupport;
    private final ObjectMapper objectMapper;

    @Autowired(required = false)
    private ChatModel chatModel;

    @Override
    @Transactional
    public PregeneratedQuestResponse generatePersonalizedQuest(UUID playerId, GenerateQuestRequest request) {
        String npcCode = normalizeNpcCode(request.npcCode());
        ensureNpcExists(npcCode);

        // Zero-latency hit if a non-expired READY quest is already waiting in pool for this NPC
        Optional<PregeneratedQuest> pooledOpt = pregeneratedQuestRepository
                .findFirstByPlayerIdAndNpcCodeAndStatus(playerId, npcCode, PregenStatus.READY)
                .filter(q -> q.getExpiresAt().isAfter(Instant.now()));

        if (pooledOpt.isPresent()) {
            PregeneratedQuest pooled = pooledOpt.get();
            pooled.setStatus(PregenStatus.ASSIGNED);
            pooled.setAssignedAt(Instant.now());
            pooled = pregeneratedQuestRepository.save(pooled);
            enqueueQuestAssignedEvent(playerId, pooled);
            return toResponse(pooled);
        }

        PregeneratedQuest created = generateAndSaveQuest(playerId, npcCode, request.context(), null, true);
        return toResponse(created);
    }

    @Override
    @Transactional(readOnly = true)
    public List<PregeneratedQuestResponse> getReadyQuests(UUID playerId) {
        return pregeneratedQuestRepository.findByPlayerIdAndStatusAndExpiresAtAfter(
                        playerId, PregenStatus.READY, Instant.now())
                .stream()
                .map(this::toResponse)
                .toList();
    }

    @Override
    @Transactional
    public void ensureStarterOrPlaystyleQuest(UUID playerId, String npcCode, String playstyleTag, UUID sourceEventId) {
        long recentCount = pregeneratedQuestRepository.countByPlayerIdAndCreatedAtAfter(
                playerId, Instant.now().minus(24, ChronoUnit.HOURS));
        if (recentCount >= MAX_DAILY_AI_QUESTS) {
            log.debug("Player {} already has {} AI quests in last 24h; skipping background generation", playerId, recentCount);
            return;
        }
        String safeNpc = normalizeNpcCode(npcCode);
        ensureNpcExists(safeNpc);
        String context = (playstyleTag != null && !playstyleTag.isBlank())
                ? "Playstyle: " + playstyleTag
                : "New farmer starter quest";
        generateAndSaveQuest(playerId, safeNpc, context, sourceEventId, true);
    }

    private PregeneratedQuest generateAndSaveQuest(
            UUID playerId,
            String npcCode,
            String context,
            UUID sourceEventId,
            boolean assignImmediately
    ) {
        List<QuestGenerationRule> rules = ruleRepository.findByIsActiveTrueOrderByPriorityAsc();
        if (rules.isEmpty()) {
            throw new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "No active quest generation rules configured");
        }
        QuestGenerationRule rule = selectMatchingRule(rules, context);

        GeneratedQuestDto proposal = proposeQuestViaLlm(playerId, npcCode, context, rule);

        // Rule #10: Guardrail Clamping with Math.clamp & whitelist verification
        String rawItem = proposal != null ? proposal.targetItemCode() : null;
        String safeItemCode = (rawItem != null && rule.getAllowedItems().contains(rawItem.trim()))
                ? rawItem.trim()
                : rule.getAllowedItems().getFirst();

        String rawGoal = proposal != null ? proposal.goalType() : null;
        String chosenGoal = (rawGoal != null && rule.getAllowedGoals().stream().anyMatch(g -> g.equalsIgnoreCase(rawGoal.trim())))
                ? rawGoal.trim()
                : rule.getAllowedGoals().getFirst();
        String safeGoalType = mapToSocialQuestGoalType(chosenGoal);

        int proposedTarget = proposal != null ? proposal.goalTarget() : rule.getMinTargetQty();
        long proposedCoins = proposal != null ? proposal.coinReward() : rule.getMaxCoinReward() / 2;
        long proposedXp = proposal != null ? proposal.xpReward() : rule.getMaxXpReward() / 2;

        int clampedTarget = Math.clamp(proposedTarget, rule.getMinTargetQty(), rule.getMaxTargetQty());
        long clampedCoins = Math.clamp(proposedCoins, 10L, rule.getMaxCoinReward());
        long clampedXp = Math.clamp(proposedXp, 5L, rule.getMaxXpReward());

        String safeTitle = (proposal != null && proposal.title() != null && !proposal.title().isBlank())
                ? truncate(proposal.title().trim(), 120)
                : buildDefaultTitle(safeGoalType, safeItemCode, clampedTarget);

        String dialogueText = (proposal != null && proposal.dialogueText() != null && !proposal.dialogueText().isBlank())
                ? proposal.dialogueText().trim()
                : String.format("Chào bác nông dân! Tôi đang cần %d %s (%s). Bạn giúp tôi một tay nhé?",
                clampedTarget, safeItemCode, safeGoalType);

        Map<String, Object> rewardMap = new LinkedHashMap<>();
        rewardMap.put("coins", clampedCoins);
        rewardMap.put("xp", clampedXp);

        String questCode = "AI_QUEST_" + UUID.randomUUID().toString().substring(0, 8).toUpperCase(Locale.ROOT);
        Map<String, Object> questPayload = new LinkedHashMap<>();
        questPayload.put("questCode", questCode);
        questPayload.put("title", safeTitle);
        questPayload.put("goalType", safeGoalType);
        questPayload.put("goalTarget", clampedTarget);
        questPayload.put("itemCode", safeItemCode);
        questPayload.put("reward", rewardMap);

        Instant now = Instant.now();
        PregeneratedQuest pregen = PregeneratedQuest.builder()
                .playerId(playerId)
                .npcCode(npcCode)
                .ruleId(rule.getRuleId())
                .sourceEventId(sourceEventId)
                .questPayload(questPayload)
                .dialogueText(dialogueText)
                .status(assignImmediately ? PregenStatus.ASSIGNED : PregenStatus.READY)
                .expiresAt(now.plus(24, ChronoUnit.HOURS))
                .assignedAt(assignImmediately ? now : null)
                .createdAt(now)
                .build();

        pregen = pregeneratedQuestRepository.save(pregen);

        if (assignImmediately) {
            enqueueQuestAssignedEvent(playerId, pregen);
        }

        log.info("Generated guardrail-clamped quest {} (goal={}, target={}, coins={}, xp={}) for player {} via {}",
                questCode, safeGoalType, clampedTarget, clampedCoins, clampedXp, playerId, npcCode);

        return pregen;
    }

    private GeneratedQuestDto proposeQuestViaLlm(
            UUID playerId,
            String npcCode,
            String context,
            QuestGenerationRule rule
    ) {
        if (chatModel == null) {
            llmAuditSupport.saveLog(playerId, LlmPurpose.QUEST_GEN, aiProperties.getChatModel(),
                    0, 0, 0, 0L, LlmStatus.FAILED, "ChatModel bean is unavailable");
            return null;
        }

        BeanOutputConverter<GeneratedQuestDto> converter = new BeanOutputConverter<>(GeneratedQuestDto.class);
        String promptText = String.format("""
                Bạn là hệ thống tạo nhiệm vụ cho NPC "%s" trong game nông trại FarmLife.
                Ngữ cảnh người chơi: %s.
                Quy tắc bắt buộc:
                - Chỉ chọn targetItemCode trong danh sách: %s
                - Chỉ chọn goalType trong danh sách: %s
                - goalTarget từ %d đến %d
                - coinReward tối đa %d, xpReward tối đa %d
                - Viết title và dialogueText bằng tiếng Việt tự nhiên, ngắn gọn.
                %s
                """,
                npcCode,
                context != null ? context : "normal gameplay",
                rule.getAllowedItems(),
                rule.getAllowedGoals(),
                rule.getMinTargetQty(),
                rule.getMaxTargetQty(),
                rule.getMaxCoinReward(),
                rule.getMaxXpReward(),
                converter.getFormat());

        String modelName = aiProperties.getChatModel();
        long startMs = System.currentTimeMillis();
        ChatResponse response = null;
        LlmStatus status = LlmStatus.SUCCESS;
        String errorMessage = null;
        String rawText = null;

        try {
            OllamaChatOptions options = OllamaChatOptions.builder()
                    .model(modelName)
                    .temperature(0.4)
                    .format("json")
                    .build();
            response = chatModel.call(new Prompt(promptText, options));
            rawText = response != null && response.getResult() != null
                    ? response.getResult().getOutput().getText()
                    : null;
            String cleaned = llmAuditSupport.cleanModelOutput(rawText);
            if (cleaned.isBlank()) {
                status = LlmStatus.FAILED;
                errorMessage = "Empty quest JSON from model";
                return null;
            }
            return converter.convert(cleaned);
        } catch (Exception ex) {
            status = llmAuditSupport.classifyFailure(ex);
            errorMessage = ex.getMessage();
            log.warn("LLM quest generation fallback to rule template ({}): {}", status, errorMessage);
            return null;
        } finally {
            long latencyMs = System.currentTimeMillis() - startMs;
            llmAuditSupport.recordChatCall(
                    playerId,
                    LlmPurpose.QUEST_GEN,
                    modelName,
                    promptText,
                    response,
                    rawText,
                    latencyMs,
                    status,
                    errorMessage
            );
        }
    }

    private QuestGenerationRule selectMatchingRule(List<QuestGenerationRule> rules, String context) {
        if (context != null && !context.isBlank()) {
            String low = context.toLowerCase(Locale.ROOT);
            for (QuestGenerationRule r : rules) {
                if (r.getPlayStyleTags() != null && !r.getPlayStyleTags().isEmpty()) {
                    for (String tag : r.getPlayStyleTags()) {
                        if (tag != null && low.contains(tag.toLowerCase(Locale.ROOT))) {
                            return r;
                        }
                    }
                }
            }
        }
        return rules.getFirst();
    }

    private String mapToSocialQuestGoalType(String rawGoal) {
        if (rawGoal == null) return "HARVEST";
        String low = rawGoal.trim().toLowerCase(Locale.ROOT);
        if (low.contains("harvest")) return "HARVEST";
        if (low.contains("trade") || low.contains("sell") || low.contains("deliver")) return "TRADE";
        if (low.equals("any")) return "ANY";
        return "ANY";
    }

    private String buildDefaultTitle(String goalType, String itemCode, int qty) {
        if ("HARVEST".equalsIgnoreCase(goalType)) {
            return "Thu hoạch " + qty + " " + itemCode;
        }
        if ("TRADE".equalsIgnoreCase(goalType)) {
            return "Giao thương " + qty + " " + itemCode;
        }
        return "Hoàn thành " + qty + " " + itemCode;
    }

    private void enqueueQuestAssignedEvent(UUID playerId, PregeneratedQuest pregen) {
        try {
            Map<String, Object> qp = pregen.getQuestPayload();
            Map<String, Object> eventPayload = new HashMap<>();
            eventPayload.put("eventId", UUID.randomUUID().toString());
            eventPayload.put("playerId", playerId.toString());
            eventPayload.put("questCode", String.valueOf(qp.get("questCode")));
            eventPayload.put("pregenId", pregen.getPregenId().toString());
            eventPayload.put("sourceNpcCode", pregen.getNpcCode());
            eventPayload.put("title", String.valueOf(qp.get("title")));
            eventPayload.put("goalType", String.valueOf(qp.get("goalType")));
            eventPayload.put("goalTarget", ((Number) qp.get("goalTarget")).intValue());
            eventPayload.put("rewardJson", objectMapper.writeValueAsString(qp.get("reward")));
            eventPayload.put("assignedAt", Instant.now().toString());

            outboxService.enqueue("PREGEN_QUEST", pregen.getPregenId().toString(), "quest-assigned.v1", eventPayload);
        } catch (Exception ex) {
            log.error("Failed to enqueue quest-assigned.v1 outbox event for pregen {}", pregen.getPregenId(), ex);
        }
    }

    private void ensureNpcExists(String npcCode) {
        if (npcAgentRepository.findByNpcCode(npcCode).isEmpty()) {
            throw new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "NPC not found: " + npcCode);
        }
    }

    private String normalizeNpcCode(String raw) {
        if (raw == null || raw.isBlank()) return "npc_mayor_elder";
        String trimmed = raw.trim();
        if ("mayor_thomas".equalsIgnoreCase(trimmed) || "elder_thomas".equalsIgnoreCase(trimmed)) {
            return "npc_mayor_elder";
        }
        return trimmed;
    }

    private String truncate(String s, int maxLen) {
        return s.length() <= maxLen ? s : s.substring(0, maxLen);
    }

    private PregeneratedQuestResponse toResponse(PregeneratedQuest p) {
        return new PregeneratedQuestResponse(
                p.getPregenId(),
                p.getPlayerId(),
                p.getNpcCode(),
                p.getRuleId(),
                p.getQuestPayload(),
                p.getDialogueText(),
                p.getStatus(),
                p.getExpiresAt()
        );
    }
}
