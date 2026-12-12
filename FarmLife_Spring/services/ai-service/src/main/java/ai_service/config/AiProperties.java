package ai_service.config;

import lombok.Getter;
import lombok.Setter;
import org.springframework.boot.context.properties.ConfigurationProperties;
import org.springframework.stereotype.Component;

@Component
@ConfigurationProperties(prefix = "farmlife.ai")
@Getter
@Setter
public class AiProperties {

    private String chatModel = "qwen2.5:1.5b";
    private String embeddingModel = "qwen3-embedding:0.6b";
    private int embeddingDimensions = 768;
    private String scheduleZone = "Asia/Ho_Chi_Minh";
    private RagProperties rag = new RagProperties();
    private MarketRumorProperties marketRumor = new MarketRumorProperties();

    @Getter
    @Setter
    public static class RagProperties {
        private String docsLocation = "classpath:rag/*.md";
        private int topK = 4;
        private double maxDistance = 0.65;
        private boolean ingestOnStartup = true;
        private long retryIntervalMs = 60000L;
        private long embeddingTimeoutMs = 3000L;
        private long chatTimeoutMs = 8000L;
    }

    @Getter
    @Setter
    public static class MarketRumorProperties {
        private double minPercentChange = 5.0;
    }
}
