package ai_service.service;

import ai_service.dto.AskGuideRequest;
import ai_service.dto.AskGuideResponse;
import ai_service.entity.KnowledgeChunk;

import java.util.List;
import java.util.UUID;

public interface RagKnowledgeService {

    AskGuideResponse askGuide(UUID playerId, AskGuideRequest request);

    List<KnowledgeChunk> retrieveRelevantChunks(String query, String category, int limit);
}
