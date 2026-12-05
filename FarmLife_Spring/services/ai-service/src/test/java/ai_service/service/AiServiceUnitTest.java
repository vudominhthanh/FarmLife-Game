package ai_service.service;

import ai_service.config.AiProperties;
import ai_service.dto.*;
import ai_service.entity.*;
import ai_service.entity.enums.*;
import ai_service.repository.*;
import ai_service.service.impl.*;
import com.pgvector.PGvector;
import ai_service.kafka.AiKafkaConsumer;
import ai_service.scheduler.NpcScheduleScheduler;
import commonlib.contracts.MarketPriceTickEvent;
import commonlib.contracts.PlayerCreatedEvent;
import commonlib.contracts.PlaystyleUpdatedEvent;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.mockito.ArgumentCaptor;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.ai.chat.messages.AssistantMessage;
import org.springframework.ai.chat.model.ChatModel;
import org.springframework.ai.chat.model.ChatResponse;
import org.springframework.ai.chat.model.Generation;
import org.springframework.ai.chat.prompt.Prompt;
import org.springframework.ai.embedding.Embedding;
import org.springframework.ai.embedding.EmbeddingModel;
import org.springframework.ai.embedding.EmbeddingRequest;
import org.springframework.ai.embedding.EmbeddingResponse;
import org.springframework.test.util.ReflectionTestUtils;
import tools.jackson.databind.ObjectMapper;
import tools.jackson.databind.json.JsonMapper;

import java.time.Instant;
import java.util.*;

import static org.assertj.core.api.Assertions.assertThat;
import static org.mockito.ArgumentMatchers.*;
import static org.mockito.Mockito.*;

@ExtendWith(MockitoExtension.class)
class AiServiceUnitTest {

    @Mock private KnowledgeChunkRepository knowledgeChunkRepository;
    @Mock private LlmCallLogRepository llmCallLogRepository;
    @Mock private NpcAgentRepository npcAgentRepository;
    @Mock private NpcPlayerMemoryRepository memoryRepository;
    @Mock private QuestGenerationRuleRepository ruleRepository;
    @Mock private PregeneratedQuestRepository pregeneratedQuestRepository;
    @Mock private ProcessedEventRepository processedEventRepository;
    @Mock private AiOutboxService outboxService;
    @Mock private ChatModel chatModel;
    @Mock private EmbeddingModel embeddingModel;

    private AiProperties aiProperties;
    private LlmAuditSupport llmAuditSupport;
    private ObjectMapper objectMapper;

    @BeforeEach
    void setUp() {
        aiProperties = new AiProperties();
        aiProperties.setChatModel("qwen2.5:1.5b");
        aiProperties.setEmbeddingModel("qwen3-embedding:0.6b");
        aiProperties.setEmbeddingDimensions(768);
        aiProperties.getRag().setDocsLocation("classpath:rag/*.md");
        aiProperties.getRag().setTopK(4);
        aiProperties.getRag().setMaxDistance(0.65);

        llmAuditSupport = new LlmAuditSupport(llmCallLogRepository);
        objectMapper = JsonMapper.builder().build();
    }

    @Test
    void embeddingSupport_normalizes1024VectorToUnit768() {
        EmbeddingSupportServiceImpl service = new EmbeddingSupportServiceImpl(aiProperties);
        ReflectionTestUtils.setField(service, "embeddingModel", embeddingModel);

        float[] raw1024 = new float[1024];
        Arrays.fill(raw1024, 2.0f);
        when(embeddingModel.call(any(EmbeddingRequest.class)))
                .thenReturn(new EmbeddingResponse(List.of(new Embedding(raw1024, 0))));

        Optional<String> literalOpt = service.embedQueryAsVectorLiteral("Làm sao trồng bí ngô?");
        assertThat(literalOpt).isPresent();
        String[] parts = literalOpt.get().replace("[", "").replace("]", "").split(",");
        assertThat(parts).hasSize(768);

        double sumSq = 0.0;
        for (String p : parts) {
            double v = Double.parseDouble(p);
            sumSq += v * v;
        }
        assertThat(sumSq).isBetween(0.99, 1.01);
    }

    @Test
    void ragIngestion_parsesAllSectionsAndUpsertsRealVectors() {
        EmbeddingSupportServiceImpl embedSvc = new EmbeddingSupportServiceImpl(aiProperties);
        ReflectionTestUtils.setField(embedSvc, "embeddingModel", embeddingModel);

        float[] vec768 = new float[768];
        vec768[0] = 1.0f;
        when(embeddingModel.call(any(EmbeddingRequest.class)))
                .thenReturn(new EmbeddingResponse(List.of(new Embedding(vec768, 0))));

        KnowledgeChunk obsoleteV3 = KnowledgeChunk.builder()
                .chunkId(UUID.randomUUID())
                .docCategory(DocCategory.CROP_GUIDE)
                .refCode("guide_seasons_crops")
                .chunkIndex(0)
                .title("Old seed")
                .content("Old")
                .contentHash("0".repeat(64))
                .metadata(Map.of())
                .embedding(new PGvector(new float[768]))
                .build();
        when(knowledgeChunkRepository.findAll()).thenReturn(List.of(obsoleteV3));

        RagIngestionServiceImpl ingestion = new RagIngestionServiceImpl(
                aiProperties, knowledgeChunkRepository, embedSvc, llmAuditSupport, objectMapper);

        ReindexResponse response = ingestion.reindexAll();

        assertThat(response.ollamaSucceeded()).isTrue();
        assertThat(response.parsedChunks()).isGreaterThanOrEqualTo(13);
        assertThat(response.upsertedChunks()).isEqualTo(response.parsedChunks());
        assertThat(response.removedObsoleteChunks()).isEqualTo(1);
        verify(knowledgeChunkRepository, times(response.parsedChunks()))
                .upsertChunkNative(any(), anyString(), anyString(), anyInt(), anyString(), anyString(), anyString(), anyString(), anyInt(), anyString());
        verify(knowledgeChunkRepository).deleteById(obsoleteV3.getChunkId());
    }

    @Test
    void ragKnowledge_askGuideUsesVectorSearchAndStripsThinkTags() {
        EmbeddingSupportService embeddingSupport = mock(EmbeddingSupportService.class);
        RagIngestionService ragIngestionService = mock(RagIngestionService.class);
        RagKnowledgeServiceImpl service = new RagKnowledgeServiceImpl(
                aiProperties, knowledgeChunkRepository, embeddingSupport, ragIngestionService, llmAuditSupport);
        ReflectionTestUtils.setField(service, "chatModel", chatModel);

        KnowledgeChunk siloChunk = KnowledgeChunk.builder()
                .chunkId(UUID.randomUUID())
                .docCategory(DocCategory.CRAFTING_RECIPE)
                .refCode("storage_containers_spoilage")
                .chunkIndex(0)
                .title("Phân biệt Rương, Silo và Storage")
                .content("Silo 32 ô chuyên chứa nông sản thu hoạch và chống hỏng vĩnh viễn.")
                .build();

        when(embeddingSupport.embedQueryAsVectorLiteral(anyString())).thenReturn(Optional.of("[0.1,0.2]"));
        when(knowledgeChunkRepository.findSimilarChunksWithinDistance(anyString(), anyDouble(), anyInt()))
                .thenReturn(List.of(siloChunk));
        when(chatModel.call(any(Prompt.class)))
                .thenReturn(new ChatResponse(List.of(new Generation(new AssistantMessage("<think>internal</think>Silo có 32 ô giúp bảo quản nông sản vĩnh viễn.")))));

        AskGuideResponse res = service.askGuide(UUID.randomUUID(), new AskGuideRequest("Silo dùng để làm gì?", null));

        assertThat(res.answer()).isEqualTo("Silo có 32 ô giúp bảo quản nông sản vĩnh viễn.");
        assertThat(res.citedChunkTitles()).containsExactly("Phân biệt Rương, Silo và Storage");

        ArgumentCaptor<LlmCallLog> logCaptor = ArgumentCaptor.forClass(LlmCallLog.class);
        verify(llmCallLogRepository).save(logCaptor.capture());
        assertThat(logCaptor.getValue().getStatus()).isEqualTo(LlmStatus.SUCCESS);
        assertThat(logCaptor.getValue().getModel()).isEqualTo("qwen2.5:1.5b");
        assertThat(logCaptor.getValue().getPurpose()).isEqualTo(LlmPurpose.RAG_GUIDE);
    }

    @Test
    void ragKnowledge_logsFailedStatusWhenChatModelThrows() {
        EmbeddingSupportService embeddingSupport = mock(EmbeddingSupportService.class);
        RagIngestionService ragIngestionService = mock(RagIngestionService.class);
        RagKnowledgeServiceImpl service = new RagKnowledgeServiceImpl(
                aiProperties, knowledgeChunkRepository, embeddingSupport, ragIngestionService, llmAuditSupport);
        ReflectionTestUtils.setField(service, "chatModel", chatModel);

        KnowledgeChunk chunk = KnowledgeChunk.builder()
                .chunkId(UUID.randomUUID())
                .docCategory(DocCategory.CROP_GUIDE)
                .refCode("crop_farming_workflow")
                .chunkIndex(0)
                .title("Quy trình trồng trọt")
                .content("Dùng Cuốc cày đất, gieo hạt và tưới nước.")
                .build();

        when(embeddingSupport.embedQueryAsVectorLiteral(anyString())).thenReturn(Optional.empty());
        when(knowledgeChunkRepository.findByKeyword(isNull(), anyString(), anyInt())).thenReturn(List.of(chunk));
        when(chatModel.call(any(Prompt.class))).thenThrow(new RuntimeException("Connection refused"));

        AskGuideResponse res = service.askGuide(UUID.randomUUID(), new AskGuideRequest("Cách trồng trọt?", null));

        assertThat(res.answer()).contains("Quy trình trồng trọt");
        ArgumentCaptor<LlmCallLog> logCaptor = ArgumentCaptor.forClass(LlmCallLog.class);
        verify(llmCallLogRepository).save(logCaptor.capture());
        assertThat(logCaptor.getValue().getStatus()).isEqualTo(LlmStatus.FAILED);
        assertThat(logCaptor.getValue().getErrorMessage()).contains("Connection refused");
    }

    @Test
    void npcAgent_usesRagUpdatesMemoryAndTransitionsFsm() {
        RagKnowledgeService ragKnowledgeService = mock(RagKnowledgeService.class);
        EmbeddingSupportService embeddingSupport = mock(EmbeddingSupportService.class);
        NpcAgentServiceImpl service = new NpcAgentServiceImpl(
                aiProperties, npcAgentRepository, memoryRepository, outboxService,
                ragKnowledgeService, embeddingSupport, llmAuditSupport);
        ReflectionTestUtils.setField(service, "chatModel", chatModel);

        NpcAgent elder = NpcAgent.builder()
                .npcCode("npc_mayor_elder")
                .displayName("Elder Thomas")
                .role(NpcRole.MAYOR)
                .personaPrompt("Bạn là Elder Thomas.")
                .favoriteItems(List.of())
                .dislikedItems(List.of())
                .llmModel("qwen2.5:1.5b")
                .fsmState(FsmState.IDLE)
                .currentMapCode("town_hall")
                .coordX(0)
                .coordY(0)
                .build();

        UUID playerId = UUID.randomUUID();
        when(npcAgentRepository.findByNpcCode("npc_mayor_elder")).thenReturn(Optional.of(elder));
        when(memoryRepository.findByNpcCodeAndPlayerId("npc_mayor_elder", playerId)).thenReturn(Optional.empty());
        when(ragKnowledgeService.retrieveRelevantChunks(anyString(), isNull(), eq(2))).thenReturn(List.of());
        when(chatModel.call(any(Prompt.class)))
                .thenReturn(new ChatResponse(List.of(new Generation(new AssistantMessage("Chào cháu, hôm nay làng cần thêm bí ngô!")))));
        when(memoryRepository.saveAndFlush(any(NpcPlayerMemory.class))).thenAnswer(inv -> {
            NpcPlayerMemory m = inv.getArgument(0);
            if (m.getMemoryId() == null) m.setMemoryId(UUID.randomUUID());
            return m;
        });
        when(embeddingSupport.embedDocumentAsVectorLiteral(anyString())).thenReturn(Optional.of("[0.2,0.3]"));

        NpcTalkResponse res = service.talkToNpc(playerId, "mayor_thomas", new NpcTalkRequest("Hôm nay làng cần gì ạ?"));

        assertThat(res.npcCode()).isEqualTo("npc_mayor_elder");
        assertThat(res.fsmState()).isEqualTo(FsmState.WORKING);
        assertThat(res.affectionScore()).isEqualTo(1);
        verify(memoryRepository).updateEmbeddingNative(any(UUID.class), eq("[0.2,0.3]"));
        verify(outboxService).enqueue(eq("NPC"), eq("npc_mayor_elder"), eq("npc-state-changed.v1"), anyMap());
    }

    @Test
    void questGenerator_appliesGuardrailClampingAndPublishesAssignedEvent() {
        QuestGeneratorServiceImpl service = new QuestGeneratorServiceImpl(
                aiProperties, ruleRepository, pregeneratedQuestRepository, npcAgentRepository,
                outboxService, llmAuditSupport, objectMapper);
        ReflectionTestUtils.setField(service, "chatModel", chatModel);

        NpcAgent lily = NpcAgent.builder()
                .npcCode("npc_merchant_lily")
                .displayName("Lily")
                .role(NpcRole.MERCHANT)
                .personaPrompt("Lily")
                .build();

        QuestGenerationRule traderRule = QuestGenerationRule.builder()
                .ruleId(3)
                .ruleName("trader_sell")
                .priority(30)
                .minPlayerLv(5)
                .maxPlayerLv(50)
                .playStyleTags(List.of("trader"))
                .allowedGoals(List.of("TRADE"))
                .minTargetQty(5)
                .maxTargetQty(30)
                .maxCoinReward(800L)
                .maxXpReward(150L)
                .allowedItems(List.of("crop_pumpkin", "crop_strawberry"))
                .isActive(true)
                .build();

        UUID playerId = UUID.randomUUID();
        when(npcAgentRepository.findByNpcCode("npc_merchant_lily")).thenReturn(Optional.of(lily));
        when(pregeneratedQuestRepository.findFirstByPlayerIdAndNpcCodeAndStatus(playerId, "npc_merchant_lily", PregenStatus.READY))
                .thenReturn(Optional.empty());
        when(ruleRepository.findByIsActiveTrueOrderByPriorityAsc()).thenReturn(List.of(traderRule));
        when(chatModel.call(any(Prompt.class))).thenReturn(new ChatResponse(List.of(new Generation(new AssistantMessage("""
                {
                  "title": "Bán bí ngô kiếm lời",
                  "dialogueText": "Hãy giao dịch bí ngô cho Lily nhé!",
                  "targetItemCode": "invalid_hacked_item",
                  "goalType": "TRADE",
                  "goalTarget": 999,
                  "coinReward": 999999,
                  "xpReward": 999999
                }
                """)))));
        when(pregeneratedQuestRepository.save(any(PregeneratedQuest.class))).thenAnswer(inv -> {
            PregeneratedQuest q = inv.getArgument(0);
            if (q.getPregenId() == null) q.setPregenId(UUID.randomUUID());
            return q;
        });

        PregeneratedQuestResponse res = service.generatePersonalizedQuest(
                playerId, new GenerateQuestRequest("npc_merchant_lily", "Playstyle: trader"));

        assertThat(res.ruleId()).isEqualTo(3);
        assertThat(res.status()).isEqualTo(PregenStatus.ASSIGNED);
        assertThat(res.questPayload().get("itemCode")).isEqualTo("crop_pumpkin");
        assertThat(res.questPayload().get("goalType")).isEqualTo("TRADE");
        assertThat(res.questPayload().get("goalTarget")).isEqualTo(30);
        @SuppressWarnings("unchecked")
        Map<String, Object> reward = (Map<String, Object>) res.questPayload().get("reward");
        assertThat(((Number) reward.get("coins")).longValue()).isEqualTo(800L);
        assertThat(((Number) reward.get("xp")).longValue()).isEqualTo(150L);
        verify(outboxService).enqueue(eq("PREGEN_QUEST"), anyString(), eq("quest-assigned.v1"), anyMap());
    }

    @Test
    void marketRumor_publishesOnlyForSignificantPriceSwings() {
        MarketRumorServiceImpl service = new MarketRumorServiceImpl(aiProperties, outboxService, llmAuditSupport);
        ReflectionTestUtils.setField(service, "chatModel", chatModel);

        // Small swing (< 5%) should not publish
        service.evaluateAndPublishRumor(new MarketPriceTickEvent(
                UUID.randomUUID(), "crop_wheat", 25, 26, 4.0, 100, 110, Instant.now()));
        verifyNoInteractions(outboxService);

        // Large swing (>= 5%) should publish
        when(chatModel.call(any(Prompt.class)))
                .thenReturn(new ChatResponse(List.of(new Generation(new AssistantMessage("Dâu tây đang sốt giá lên 15% ngoài chợ!")))));

        service.evaluateAndPublishRumor(new MarketPriceTickEvent(
                UUID.randomUUID(), "crop_strawberry", 120, 138, 15.0, 50, 140, Instant.now()));

        verify(outboxService).enqueue(eq("MARKET_RUMOR"), eq("crop_strawberry"), eq("market-rumor-published.v1"), anyMap());
    }

    @Test
    void aiKafkaConsumer_handlesPlayerCreatedPlaystyleAndMarketTickWithInbox() throws Exception {
        QuestGeneratorService questGen = mock(QuestGeneratorService.class);
        MarketRumorService rumorSvc = mock(MarketRumorService.class);
        AiKafkaConsumer consumer = new AiKafkaConsumer(processedEventRepository, questGen, rumorSvc, objectMapper);

        UUID ev1 = UUID.randomUUID();
        UUID playerId = UUID.randomUUID();
        when(processedEventRepository.existsById(any())).thenReturn(false);

        String playerCreatedJson = objectMapper.writeValueAsString(
                new PlayerCreatedEvent(ev1, UUID.randomUUID(), playerId, "farmer1", "Farmer One", Instant.now()));
        consumer.handlePlayerCreated(playerCreatedJson);

        verify(questGen).ensureStarterOrPlaystyleQuest(playerId, "npc_mayor_elder", "casual", ev1);
        verify(processedEventRepository).save(any(ProcessedEvent.class));

        UUID ev2 = UUID.randomUUID();
        String playstyleJson = objectMapper.writeValueAsString(
                new PlaystyleUpdatedEvent(ev2, playerId, "trader", List.of("crop_pumpkin"), List.of(), Instant.now()));
        consumer.handlePlaystyleUpdated(playstyleJson);

        verify(questGen).ensureStarterOrPlaystyleQuest(playerId, "npc_mayor_elder", "trader", ev2);
    }

    @Test
    void npcScheduleScheduler_transitionsStateAccordingToSchedule() {
        NpcScheduleScheduler scheduler = new NpcScheduleScheduler(aiProperties, npcAgentRepository, outboxService);
        NpcAgent lily = NpcAgent.builder()
                .npcCode("npc_merchant_lily")
                .displayName("Lily")
                .role(NpcRole.MERCHANT)
                .personaPrompt("Lily")
                .fsmState(FsmState.SLEEPING)
                .currentMapCode("town_square")
                .coordX(1)
                .coordY(2)
                .scheduleJson(Map.of("00:00", "IDLE"))
                .isActive(true)
                .build();

        when(npcAgentRepository.findByIsActiveTrue()).thenReturn(List.of(lily));

        scheduler.evaluateNpcSchedules();

        assertThat(lily.getFsmState()).isEqualTo(FsmState.IDLE);
        verify(npcAgentRepository).save(lily);
        verify(outboxService).enqueue(eq("NPC"), eq("npc_merchant_lily"), eq("npc-state-changed.v1"), anyMap());
    }
}
