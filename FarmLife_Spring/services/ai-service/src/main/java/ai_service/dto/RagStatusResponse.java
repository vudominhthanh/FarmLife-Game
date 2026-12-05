package ai_service.dto;

public record RagStatusResponse(
        String embeddingModel,
        String chatModel,
        int embeddingDimensions,
        long totalChunks,
        long realEmbeddedChunks,
        long pendingChunks,
        boolean ollamaReachable,
        String docsLocation
) {}
