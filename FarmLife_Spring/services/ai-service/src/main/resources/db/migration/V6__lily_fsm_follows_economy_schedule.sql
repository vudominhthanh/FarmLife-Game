-- Lily không còn lịch giờ cố định; FSM do NpcScheduleScheduler tính theo
-- cùng lịch visitor UTC 30 phút của economy-service.
UPDATE ai.npc_agents
SET schedule_json = '{}'::jsonb,
    fsm_state = 'IDLE',
    updated_at = now()
WHERE npc_code = 'npc_merchant_lily';