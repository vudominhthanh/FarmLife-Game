-- ============================================================================
-- FarmLife V6.1 · V4 DML Alignment (No DDL changes to frozen V1 tables)
-- 1. Align NPC chat model to lightweight qwen2.5:1.5b
-- 2. Align quest_generation_rules allowed_goals with social-quest-service
--    goal types (HARVEST / TRADE / ANY) so AI quests track progress properly
-- ============================================================================

UPDATE ai.npc_agents
SET llm_model = 'qwen2.5:1.5b',
    updated_at = now()
WHERE llm_model = 'qwen2.5:7b';

UPDATE ai.quest_generation_rules
SET allowed_goals = '{HARVEST}',
    updated_at = now()
WHERE rule_name = 'newbie_harvest';

UPDATE ai.quest_generation_rules
SET allowed_goals = '{TRADE}',
    updated_at = now()
WHERE rule_name IN ('casual_social', 'trader_sell');

UPDATE ai.quest_generation_rules
SET allowed_goals = '{ANY}',
    updated_at = now()
WHERE rule_name IN ('crafting_advanced', 'animal_care');
