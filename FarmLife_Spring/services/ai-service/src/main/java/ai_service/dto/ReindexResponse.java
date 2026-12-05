package ai_service.dto;

public record ReindexResponse(
        int parsedChunks,
        int upsertedChunks,
        int skippedUnchangedChunks,
        int removedObsoleteChunks,
        boolean ollamaSucceeded,
        String message
) {}
