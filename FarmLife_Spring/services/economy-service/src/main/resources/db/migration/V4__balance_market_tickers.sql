-- Reset period counters and undo seed-driven price drift.
UPDATE economy.market_tickers
SET supply_volume_24h = 0,
    demand_volume_24h = 0,
    current_price = base_price,
    ai_state = COALESCE(ai_state, '{}'::jsonb) || '{"trend":"STABLE","lastImbalance":0,"lastPercentChange":0}'::jsonb;