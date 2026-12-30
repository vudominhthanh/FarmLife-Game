package ai_service.service.impl;

import ai_service.config.AiProperties;
import ai_service.service.EmbeddingSupportService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.ai.embedding.EmbeddingModel;
import org.springframework.ai.embedding.EmbeddingRequest;
import org.springframework.ai.embedding.EmbeddingResponse;
import org.springframework.ai.ollama.api.OllamaEmbeddingOptions;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;

import java.net.HttpURLConnection;
import java.net.URI;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;

@Service
@RequiredArgsConstructor
@Slf4j
public class EmbeddingSupportServiceImpl implements EmbeddingSupportService {

    private static final String QUERY_INSTRUCTION_PREFIX =
            "Instruct: Given a FarmLife game guide question, retrieve the most relevant handbook passages\nQuery: ";

    private final ExecutorService embeddingExecutor = Executors.newVirtualThreadPerTaskExecutor();

    private final AiProperties aiProperties;

    @Value("${spring.ai.ollama.base-url:http://localhost:11434}")
    private String ollamaBaseUrl;

    @Autowired(required = false)
    private EmbeddingModel embeddingModel;

    @Override
    public Optional<String> embedQueryAsVectorLiteral(String query) {
        if (query == null || query.isBlank()) {
            return Optional.empty();
        }
        String input = QUERY_INSTRUCTION_PREFIX + query.trim();
        return embedAndFormat(input);
    }

    @Override
    public Optional<String> embedDocumentAsVectorLiteral(String documentText) {
        if (documentText == null || documentText.isBlank()) {
            return Optional.empty();
        }
        return embedAndFormat(documentText.trim());
    }

    @Override
    public boolean isOllamaReachable() {
        try {
            URI uri = URI.create(ollamaBaseUrl.replaceAll("/+$", "") + "/api/tags");
            HttpURLConnection conn = (HttpURLConnection) uri.toURL().openConnection();
            conn.setRequestMethod("GET");
            conn.setConnectTimeout(1500);
            conn.setReadTimeout(1500);
            int code = conn.getResponseCode();
            conn.disconnect();
            return code >= 200 && code < 300;
        } catch (Exception ex) {
            return false;
        }
    }

    @Override
    public String formatVectorLiteral(float[] vector) {
        StringBuilder sb = new StringBuilder(vector.length * 10);
        sb.append('[');
        for (int i = 0; i < vector.length; i++) {
            if (i > 0) sb.append(',');
            sb.append(String.format(Locale.ROOT, "%.6f", vector[i]));
        }
        sb.append(']');
        return sb.toString();
    }

    private Optional<String> embedAndFormat(String text) {
        if (embeddingModel == null) {
            log.warn("EmbeddingModel bean is not configured");
            return Optional.empty();
        }
        int targetDims = Math.max(32, aiProperties.getEmbeddingDimensions());
        try {
            OllamaEmbeddingOptions options = OllamaEmbeddingOptions.builder()
                    .model(aiProperties.getEmbeddingModel())
                    .dimensions(targetDims)
                    .build();

            EmbeddingResponse response = CompletableFuture
                    .supplyAsync(() -> embeddingModel.call(new EmbeddingRequest(List.of(text), options)), embeddingExecutor)
                    .orTimeout(Math.max(500L, aiProperties.getRag().getEmbeddingTimeoutMs()), TimeUnit.MILLISECONDS)
                    .join();
            if (response == null || response.getResults().isEmpty()) {
                return Optional.empty();
            }
            float[] raw = response.getResult().getOutput();
            if (raw == null || raw.length == 0) {
                return Optional.empty();
            }
            float[] normalized = normalizeToDimension(raw, targetDims);
            return Optional.of(formatVectorLiteral(normalized));
        } catch (Exception ex) {
            log.warn("Embedding call failed for model {}: {}", aiProperties.getEmbeddingModel(), ex.getMessage());
            return Optional.empty();
        }
    }

    /**
     * Enforces exact DB vector(768) dimensionality with MRL prefix slicing + L2 unit normalization.
     */
    private float[] normalizeToDimension(float[] raw, int targetDims) {
        float[] result = new float[targetDims];
        int len = Math.min(raw.length, targetDims);
        System.arraycopy(raw, 0, result, 0, len);

        double sumSquares = 0.0;
        for (float v : result) {
            sumSquares += (double) v * v;
        }
        if (sumSquares > 1e-12) {
            double norm = Math.sqrt(sumSquares);
            for (int i = 0; i < result.length; i++) {
                result[i] = (float) (result[i] / norm);
            }
        }
        return result;
    }
}
