package ai_service.repository;

import ai_service.entity.NpcPlayerMemory;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Modifying;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.Optional;
import java.util.UUID;

@Repository
public interface NpcPlayerMemoryRepository extends JpaRepository<NpcPlayerMemory, UUID> {
    Optional<NpcPlayerMemory> findByNpcCodeAndPlayerId(String npcCode, UUID playerId);

    @Modifying
    @Query(value = """
            UPDATE ai.npc_player_memories
            SET embedding = cast(:embedding as vector),
                summary_updated_at = now()
            WHERE memory_id = :memoryId
            """, nativeQuery = true)
    void updateEmbeddingNative(@Param("memoryId") UUID memoryId, @Param("embedding") String embedding);
}
