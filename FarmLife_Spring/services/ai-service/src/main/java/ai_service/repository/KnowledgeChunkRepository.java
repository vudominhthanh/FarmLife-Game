package ai_service.repository;

import ai_service.entity.KnowledgeChunk;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Modifying;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.UUID;

@Repository
public interface KnowledgeChunkRepository extends JpaRepository<KnowledgeChunk, UUID> {

    @Query(value = """
            SELECT * FROM ai.knowledge_chunks c
            ORDER BY c.embedding <=> cast(:embedding as vector)
            LIMIT :limit
            """, nativeQuery = true)
    List<KnowledgeChunk> findSimilarChunks(@Param("embedding") String embedding, @Param("limit") int limit);

    @Query(value = """
            SELECT * FROM ai.knowledge_chunks c
            WHERE c.doc_category = :category
            ORDER BY c.embedding <=> cast(:embedding as vector)
            LIMIT :limit
            """, nativeQuery = true)
    List<KnowledgeChunk> findSimilarChunksByCategory(
            @Param("category") String category,
            @Param("embedding") String embedding,
            @Param("limit") int limit
    );

    @Query(value = """
            SELECT * FROM ai.knowledge_chunks c
            WHERE (c.embedding <=> cast(:embedding as vector)) <= :maxDistance
            ORDER BY c.embedding <=> cast(:embedding as vector)
            LIMIT :limit
            """, nativeQuery = true)
    List<KnowledgeChunk> findSimilarChunksWithinDistance(
            @Param("embedding") String embedding,
            @Param("maxDistance") double maxDistance,
            @Param("limit") int limit
    );

    @Query(value = """
            SELECT * FROM ai.knowledge_chunks c
            WHERE c.doc_category = :category
              AND (c.embedding <=> cast(:embedding as vector)) <= :maxDistance
            ORDER BY c.embedding <=> cast(:embedding as vector)
            LIMIT :limit
            """, nativeQuery = true)
    List<KnowledgeChunk> findSimilarChunksByCategoryWithinDistance(
            @Param("category") String category,
            @Param("embedding") String embedding,
            @Param("maxDistance") double maxDistance,
            @Param("limit") int limit
    );

    @Query(value = """
            SELECT * FROM ai.knowledge_chunks c
            WHERE (:category IS NULL OR c.doc_category = :category)
              AND (LOWER(c.title) LIKE LOWER(CONCAT('%', :keyword, '%'))
                   OR LOWER(c.content) LIKE LOWER(CONCAT('%', :keyword, '%')))
            ORDER BY c.updated_at DESC
            LIMIT :limit
            """, nativeQuery = true)
    List<KnowledgeChunk> findByKeyword(
            @Param("category") String category,
            @Param("keyword") String keyword,
            @Param("limit") int limit
    );

    @Query(value = """
            SELECT COUNT(*) FROM ai.knowledge_chunks c
            WHERE c.metadata ->> 'embeddedModel' = :model
            """, nativeQuery = true)
    long countByEmbeddedModel(@Param("model") String model);

    @Modifying
    @Query(value = """
            INSERT INTO ai.knowledge_chunks (
                chunk_id, doc_category, ref_code, chunk_index, title, content,
                metadata, content_hash, token_count, embedding, last_embedded_at, updated_at
            ) VALUES (
                :chunkId, :docCategory, :refCode, :chunkIndex, :title, :content,
                cast(:metadata as jsonb), :contentHash, :tokenCount, cast(:embedding as vector), now(), now()
            )
            ON CONFLICT (doc_category, ref_code, chunk_index) DO UPDATE SET
                title = EXCLUDED.title,
                content = EXCLUDED.content,
                metadata = EXCLUDED.metadata,
                content_hash = EXCLUDED.content_hash,
                token_count = EXCLUDED.token_count,
                embedding = EXCLUDED.embedding,
                last_embedded_at = now(),
                updated_at = now()
            """, nativeQuery = true)
    void upsertChunkNative(
            @Param("chunkId") UUID chunkId,
            @Param("docCategory") String docCategory,
            @Param("refCode") String refCode,
            @Param("chunkIndex") int chunkIndex,
            @Param("title") String title,
            @Param("content") String content,
            @Param("metadata") String metadata,
            @Param("contentHash") String contentHash,
            @Param("tokenCount") int tokenCount,
            @Param("embedding") String embedding
    );
}
