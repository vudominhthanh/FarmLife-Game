-- Remove the 6 V3 handbook chunks that carry hand-made fake embeddings.
-- Real RAG content comes from classpath:rag/farmlife-knowledge-base.md and is
-- re-embedded by RagIngestionService on startup.
DELETE FROM ai.knowledge_chunks
WHERE ref_code IN (
    'guide_farming_basics',
    'guide_seasons_crops',
    'guide_windmill',
    'guide_containers_storage',
    'guide_merchant_villager',
    'guide_quests_energy'
);