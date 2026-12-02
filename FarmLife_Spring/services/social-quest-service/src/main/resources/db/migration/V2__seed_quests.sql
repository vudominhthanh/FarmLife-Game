-- ============================================================================
-- FarmLife V6.1 · Starter Static Quests Seed Data
-- ============================================================================

INSERT INTO social_quest.quests (
    quest_code, title, description, type, goal_type, goal_target,
    reward_json, is_personalized, source, source_npc_code, is_active
) VALUES
    ('QUEST_DAILY_HARVEST_1',
     'Vụ mùa khởi đầu',
     'Gieo hạt, tưới nước và thu hoạch đủ 3 nông sản bất kỳ trên nông trại của bạn.',
     'DAILY', 'HARVEST', 3,
     '{"coins": 120, "xp": 50, "items": {"seed_carrot": 3}}'::jsonb,
     FALSE, 'STATIC', 'npc_mayor_elder', TRUE),

    ('QUEST_DAILY_TRADE_1',
     'Giao thương nhộn nhịp',
     'Hoàn thành 1 giao dịch mua/bán với Thương nhân Lily hoặc giao hàng cho Dân làng.',
     'DAILY', 'TRADE', 1,
     '{"coins": 150, "xp": 60, "items": {"seed_wheat": 5}}'::jsonb,
     FALSE, 'STATIC', 'npc_merchant_lily', TRUE),

    ('QUEST_STORY_FARMER_1',
     'Nông dân chăm chỉ',
     'Thu hoạch tổng cộng 10 nông sản để mở rộng danh tiếng tại thung lũng FarmLife.',
     'STORY', 'HARVEST', 10,
     '{"coins": 350, "xp": 150, "items": {"seed_strawberry": 2}}'::jsonb,
     FALSE, 'STATIC', 'npc_mayor_elder', TRUE)
ON CONFLICT (quest_code) DO NOTHING;
