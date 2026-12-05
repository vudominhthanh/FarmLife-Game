package ai_service.service;

import java.util.Optional;

public interface EmbeddingSupportService {

    Optional<String> embedQueryAsVectorLiteral(String query);

    Optional<String> embedDocumentAsVectorLiteral(String documentText);

    boolean isOllamaReachable();

    String formatVectorLiteral(float[] vector);
}
