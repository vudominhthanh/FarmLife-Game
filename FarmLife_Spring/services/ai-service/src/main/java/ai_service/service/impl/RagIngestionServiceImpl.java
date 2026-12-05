package ai_service.service.impl;

import ai_service.config.AiProperties;
import ai_service.dto.RagStatusResponse;
import ai_service.dto.ReindexResponse;
import ai_service.entity.KnowledgeChunk;
import ai_service.entity.enums.DocCategory;
import ai_service.entity.enums.LlmPurpose;
import ai_service.entity.enums.LlmStatus;
import ai_service.repository.KnowledgeChunkRepository;
import ai_service.service.EmbeddingSupportService;
import ai_service.service.RagIngestionService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.boot.context.event.ApplicationReadyEvent;
import org.springframework.context.event.EventListener;
import org.springframework.core.io.Resource;
import org.springframework.core.io.support.PathMatchingResourcePatternResolver;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.databind.ObjectMapper;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.*;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

@Service
@RequiredArgsConstructor
@Slf4j
public class RagIngestionServiceImpl implements RagIngestionService {

    private static final Pattern SECTION_HEADER = Pattern.compile(
            "^##\\s+\\[([A-Z_]+)\\|([a-zA-Z0-9_\\-]+)(?:\\|([^\\]]*))?\\]\\s+(.+)$"
    );
    private static final int MAX_CHUNK_CHARS = 1600;

    private final AiProperties aiProperties;
    private final KnowledgeChunkRepository knowledgeChunkRepository;
    private final EmbeddingSupportService embeddingSupportService;
    private final LlmAuditSupport llmAuditSupport;
    private final ObjectMapper objectMapper;

    private final AtomicBoolean pendingSync = new AtomicBoolean(true);

    @EventListener(ApplicationReadyEvent.class)
    public void onApplicationReady() {
        if (!aiProperties.getRag().isIngestOnStartup()) {
            pendingSync.set(false);
            return;
        }
        try {
            ReindexResponse result = reindexAll();
            if (!result.ollamaSucceeded()) {
                log.warn("Initial RAG knowledge embedding deferred (Ollama not ready): {}", result.message());
            } else {
                log.info("RAG knowledge sync completed: parsed={}, upserted={}, skipped={}, removed={}",
                        result.parsedChunks(), result.upsertedChunks(), result.skippedUnchangedChunks(), result.removedObsoleteChunks());
            }
        } catch (Exception ex) {
            pendingSync.set(true);
            log.warn("Startup RAG ingestion encountered error (will retry automatically): {}", ex.getMessage());
        }
    }

    @Override
    @Transactional
    public synchronized ReindexResponse reindexAll() {
        long startMs = System.currentTimeMillis();
        List<ParsedChunk> parsedChunks = loadAndParseDocuments();
        if (parsedChunks.isEmpty()) {
            pendingSync.set(false);
            return new ReindexResponse(0, 0, 0, 0, true, "No RAG markdown sections found at " + aiProperties.getRag().getDocsLocation());
        }

        List<KnowledgeChunk> existingList = knowledgeChunkRepository.findAll();
        Map<String, KnowledgeChunk> existingByKey = new HashMap<>();
        for (KnowledgeChunk chunk : existingList) {
            existingByKey.put(chunkKey(chunk.getDocCategory().name(), chunk.getRefCode(), chunk.getChunkIndex()), chunk);
        }

        String targetModel = aiProperties.getEmbeddingModel();
        int targetDims = aiProperties.getEmbeddingDimensions();

        int upserted = 0;
        int skipped = 0;
        int failed = 0;
        Set<String> validKeys = new HashSet<>();

        for (ParsedChunk parsed : parsedChunks) {
            String key = chunkKey(parsed.category().name(), parsed.refCode(), parsed.chunkIndex());
            validKeys.add(key);

            KnowledgeChunk existing = existingByKey.get(key);
            boolean hashMatches = existing != null && parsed.contentHash().equals(existing.getContentHash());
            boolean modelMatches = existing != null && existing.getMetadata() != null
                    && targetModel.equals(existing.getMetadata().get("embeddedModel"));

            if (hashMatches && modelMatches) {
                skipped++;
                continue;
            }

            String textToEmbed = parsed.title() + "\n" + parsed.content();
            Optional<String> vectorOpt = embeddingSupportService.embedDocumentAsVectorLiteral(textToEmbed);
            if (vectorOpt.isEmpty()) {
                failed++;
                continue;
            }

            Map<String, Object> metadata = new LinkedHashMap<>();
            metadata.put("tags", parsed.tags());
            metadata.put("sourceFile", parsed.sourceFile());
            metadata.put("embeddedModel", targetModel);
            metadata.put("embeddedDims", targetDims);

            String metadataJson;
            try {
                metadataJson = objectMapper.writeValueAsString(metadata);
            } catch (Exception ex) {
                metadataJson = "{}";
            }

            UUID chunkId = existing != null ? existing.getChunkId() : UUID.randomUUID();
            knowledgeChunkRepository.upsertChunkNative(
                    chunkId,
                    parsed.category().name(),
                    parsed.refCode(),
                    parsed.chunkIndex(),
                    parsed.title(),
                    parsed.content(),
                    metadataJson,
                    parsed.contentHash(),
                    parsed.tokenCount(),
                    vectorOpt.get()
            );
            upserted++;
        }

        int removed = 0;
        if (failed == 0) {
            for (KnowledgeChunk existing : existingList) {
                String key = chunkKey(existing.getDocCategory().name(), existing.getRefCode(), existing.getChunkIndex());
                if (!validKeys.contains(key)) {
                    knowledgeChunkRepository.deleteById(existing.getChunkId());
                    removed++;
                }
            }
            pendingSync.set(false);
        } else {
            pendingSync.set(true);
        }

        long latencyMs = System.currentTimeMillis() - startMs;
        if (upserted > 0 || failed > 0) {
            int approxTokens = parsedChunks.stream().mapToInt(ParsedChunk::tokenCount).sum();
            llmAuditSupport.saveLog(
                    null,
                    LlmPurpose.EMBEDDING,
                    targetModel,
                    approxTokens,
                    0,
                    approxTokens,
                    latencyMs,
                    failed == 0 ? LlmStatus.SUCCESS : LlmStatus.FAILED,
                    failed == 0 ? null : "Failed to embed " + failed + " knowledge chunks (Ollama unreachable or model missing)"
            );
        }

        boolean succeeded = failed == 0;
        String msg = succeeded
                ? String.format("Indexed %d chunks (%d updated, %d unchanged, %d obsolete removed)", parsedChunks.size(), upserted, skipped, removed)
                : String.format("Ollama embedding failed for %d/%d chunks. Ensure Ollama is running and '%s' is pulled.", failed, parsedChunks.size(), targetModel);
        return new ReindexResponse(parsedChunks.size(), upserted, skipped, removed, succeeded, msg);
    }

    @Override
    @Transactional
    public void ensureKnowledgeEmbeddedIfNeeded() {
        if (!pendingSync.get()) {
            long total = knowledgeChunkRepository.count();
            long embedded = knowledgeChunkRepository.countByEmbeddedModel(aiProperties.getEmbeddingModel());
            if (total > 0 && embedded >= total) {
                return;
            }
        }
        reindexAll();
    }

    @Override
    public boolean hasPendingChunks() {
        if (pendingSync.get()) return true;
        long total = knowledgeChunkRepository.count();
        long embedded = knowledgeChunkRepository.countByEmbeddedModel(aiProperties.getEmbeddingModel());
        return total == 0 || embedded < total;
    }

    @Override
    @Transactional(readOnly = true)
    public RagStatusResponse getStatus() {
        long total = knowledgeChunkRepository.count();
        long embedded = knowledgeChunkRepository.countByEmbeddedModel(aiProperties.getEmbeddingModel());
        long pending = Math.max(0L, total - embedded);
        boolean reachable = embeddingSupportService.isOllamaReachable();
        return new RagStatusResponse(
                aiProperties.getEmbeddingModel(),
                aiProperties.getChatModel(),
                aiProperties.getEmbeddingDimensions(),
                total,
                embedded,
                pending,
                reachable,
                aiProperties.getRag().getDocsLocation()
        );
    }

    private List<ParsedChunk> loadAndParseDocuments() {
        List<ParsedChunk> result = new ArrayList<>();
        PathMatchingResourcePatternResolver resolver = new PathMatchingResourcePatternResolver();
        try {
            Resource[] resources = resolver.getResources(aiProperties.getRag().getDocsLocation());
            for (Resource res : resources) {
                if (!res.exists() || !res.isReadable()) continue;
                String filename = res.getFilename() != null ? res.getFilename() : "knowledge.md";
                result.addAll(parseSingleResource(res, filename));
            }
        } catch (Exception ex) {
            log.error("Failed to scan RAG documents at {}: {}", aiProperties.getRag().getDocsLocation(), ex.getMessage());
        }
        return result;
    }

    private List<ParsedChunk> parseSingleResource(Resource res, String sourceFile) throws Exception {
        List<ParsedChunk> chunks = new ArrayList<>();
        try (BufferedReader reader = new BufferedReader(new InputStreamReader(res.getInputStream(), StandardCharsets.UTF_8))) {
            DocCategory currentCategory = null;
            String currentRefCode = null;
            List<String> currentTags = List.of();
            String currentTitle = null;
            StringBuilder body = new StringBuilder();

            String line;
            while ((line = reader.readLine()) != null) {
                Matcher matcher = SECTION_HEADER.matcher(line.trim());
                if (matcher.matches()) {
                    if (currentCategory != null && currentRefCode != null && !body.isEmpty()) {
                        chunks.addAll(splitIntoChunks(currentCategory, currentRefCode, currentTags, currentTitle, body.toString().trim(), sourceFile));
                    }
                    currentCategory = parseCategory(matcher.group(1));
                    currentRefCode = truncate(matcher.group(2).trim(), 50);
                    currentTags = parseTags(matcher.group(3));
                    currentTitle = truncate(matcher.group(4).trim(), 150);
                    body.setLength(0);
                } else if (currentCategory != null) {
                    body.append(line).append('\n');
                }
            }
            if (currentCategory != null && currentRefCode != null && !body.isEmpty()) {
                chunks.addAll(splitIntoChunks(currentCategory, currentRefCode, currentTags, currentTitle, body.toString().trim(), sourceFile));
            }
        }
        return chunks;
    }

    private List<ParsedChunk> splitIntoChunks(
            DocCategory category,
            String refCode,
            List<String> tags,
            String title,
            String fullBody,
            String sourceFile
    ) {
        if (fullBody.isBlank()) return List.of();
        if (fullBody.length() <= MAX_CHUNK_CHARS) {
            return List.of(buildParsedChunk(category, refCode, 0, tags, title, fullBody, sourceFile));
        }

        List<ParsedChunk> parts = new ArrayList<>();
        String[] paragraphs = fullBody.split("\\n");
        StringBuilder current = new StringBuilder();
        int index = 0;

        for (String p : paragraphs) {
            if (!current.isEmpty() && current.length() + p.length() + 1 > MAX_CHUNK_CHARS) {
                parts.add(buildParsedChunk(category, refCode, index++, tags, title, current.toString().trim(), sourceFile));
                current.setLength(0);
            }
            current.append(p).append('\n');
        }
        if (!current.isEmpty()) {
            parts.add(buildParsedChunk(category, refCode, index, tags, title, current.toString().trim(), sourceFile));
        }
        return parts;
    }

    private ParsedChunk buildParsedChunk(
            DocCategory category,
            String refCode,
            int chunkIndex,
            List<String> tags,
            String title,
            String content,
            String sourceFile
    ) {
        String hashInput = category.name() + "|" + refCode + "|" + chunkIndex + "|" + title + "|" + content;
        String contentHash = sha256Hex(hashInput);
        int tokenCount = llmAuditSupport.estimateTokens(title + "\n" + content);
        return new ParsedChunk(category, refCode, chunkIndex, tags, title, content, contentHash, tokenCount, sourceFile);
    }

    private DocCategory parseCategory(String raw) {
        try {
            return DocCategory.valueOf(raw.trim().toUpperCase(Locale.ROOT));
        } catch (Exception ex) {
            return DocCategory.WORLD_LORE;
        }
    }

    private List<String> parseTags(String rawTags) {
        if (rawTags == null || rawTags.isBlank()) return List.of();
        return Arrays.stream(rawTags.split(","))
                .map(String::trim)
                .filter(s -> !s.isEmpty())
                .toList();
    }

    private String chunkKey(String category, String refCode, int chunkIndex) {
        return category + "::" + refCode + "::" + chunkIndex;
    }

    private String truncate(String s, int maxLen) {
        return s.length() <= maxLen ? s : s.substring(0, maxLen);
    }

    private String sha256Hex(String input) {
        try {
            MessageDigest md = MessageDigest.getInstance("SHA-256");
            byte[] bytes = md.digest(input.getBytes(StandardCharsets.UTF_8));
            StringBuilder sb = new StringBuilder(bytes.length * 2);
            for (byte b : bytes) {
                sb.append(String.format("%02x", b));
            }
            return sb.toString();
        } catch (Exception ex) {
            return UUID.nameUUIDFromBytes(input.getBytes(StandardCharsets.UTF_8)).toString().replace("-", "") + "0".repeat(32);
        }
    }

    private record ParsedChunk(
            DocCategory category,
            String refCode,
            int chunkIndex,
            List<String> tags,
            String title,
            String content,
            String contentHash,
            int tokenCount,
            String sourceFile
    ) {}
}
