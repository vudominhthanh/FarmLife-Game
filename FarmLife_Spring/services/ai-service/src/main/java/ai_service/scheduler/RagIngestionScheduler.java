package ai_service.scheduler;

import ai_service.service.RagIngestionService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;

@Component
@RequiredArgsConstructor
@Slf4j
public class RagIngestionScheduler {

    private final RagIngestionService ragIngestionService;

    @Scheduled(fixedDelayString = "${farmlife.ai.rag.retry-interval-ms:60000}")
    public void retryPendingEmbeddingsIfNeeded() {
        if (!ragIngestionService.hasPendingChunks()) {
            return;
        }
        try {
            var res = ragIngestionService.reindexAll();
            if (res.ollamaSucceeded() && res.upsertedChunks() > 0) {
                log.info("Background RAG reindex succeeded: {}", res.message());
            }
        } catch (Exception ex) {
            log.debug("Background RAG reindex skipped: {}", ex.getMessage());
        }
    }
}
