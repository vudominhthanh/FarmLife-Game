package ai_service.service;

import ai_service.dto.RagStatusResponse;
import ai_service.dto.ReindexResponse;

public interface RagIngestionService {

    ReindexResponse reindexAll();

    void ensureKnowledgeEmbeddedIfNeeded();

    boolean hasPendingChunks();

    RagStatusResponse getStatus();
}
