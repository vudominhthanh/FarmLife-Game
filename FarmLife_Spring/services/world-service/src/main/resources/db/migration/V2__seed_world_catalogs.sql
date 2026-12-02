-- ============================================================================
-- FarmLife V6.1 · World Crops & Windmill Recipes Seed Data
-- ============================================================================

INSERT INTO world.crops_catalog (
    crop_code, seed_item_code, harvest_item_code, name,
    stage_durations, regrow_sec, min_yield, max_yield,
    allowed_seasons, sprite_asset_keys, is_active
) VALUES
    ('crop_wheat', 'seed_wheat', 'crop_wheat', 'Lúa mì vàng',
     ARRAY[10, 15, 20], NULL, 2, 3,
     ARRAY['spring', 'summer', 'autumn'],
     ARRAY['crops/wheat/v1/stage0.webp', 'crops/wheat/v1/stage1.webp', 'crops/wheat/v1/stage2.webp', 'crops/wheat/v1/ready.webp'],
     TRUE),

    ('crop_carrot', 'seed_carrot', 'crop_carrot', 'Cà rốt tươi',
     ARRAY[12, 18, 25], NULL, 2, 3,
     ARRAY['spring', 'autumn', 'summer'],
     ARRAY['crops/carrot/v1/stage0.webp', 'crops/carrot/v1/stage1.webp', 'crops/carrot/v1/stage2.webp', 'crops/carrot/v1/ready.webp'],
     TRUE),

    ('crop_corn', 'seed_corn', 'crop_corn', 'Bắp ngô ngọt',
     ARRAY[15, 20, 30], 90, 2, 4,
     ARRAY['spring', 'summer', 'autumn'],
     ARRAY['crops/corn/v1/stage0.webp', 'crops/corn/v1/stage1.webp', 'crops/corn/v1/stage2.webp', 'crops/corn/v1/ready.webp'],
     TRUE),

    ('crop_tomato', 'seed_tomato', 'crop_tomato', 'Cà chua chín',
     ARRAY[15, 25, 30], 100, 2, 4,
     ARRAY['spring', 'summer'],
     ARRAY['crops/tomato/v1/stage0.webp', 'crops/tomato/v1/stage1.webp', 'crops/tomato/v1/stage2.webp', 'crops/tomato/v1/ready.webp'],
     TRUE),

    ('crop_pumpkin', 'seed_pumpkin', 'crop_pumpkin', 'Bí ngô khổng lồ',
     ARRAY[20, 30, 40], NULL, 1, 2,
     ARRAY['spring', 'autumn'],
     ARRAY['crops/pumpkin/v1/stage0.webp', 'crops/pumpkin/v1/stage1.webp', 'crops/pumpkin/v1/stage2.webp', 'crops/pumpkin/v1/ready.webp'],
     TRUE),

    ('crop_strawberry', 'seed_strawberry', 'crop_strawberry', 'Dâu tây mọng',
     ARRAY[20, 30, 45], 120, 2, 4,
     ARRAY['spring', 'summer'],
     ARRAY['crops/strawberry/v1/stage0.webp', 'crops/strawberry/v1/stage1.webp', 'crops/strawberry/v1/stage2.webp', 'crops/strawberry/v1/ready.webp'],
     TRUE)
ON CONFLICT (crop_code) DO NOTHING;

INSERT INTO world.recipes_catalog (
    recipe_code, output_item_code, output_qty, craft_time_sec,
    required_level, ingredients, machine_type, icon_asset_key, is_active
) VALUES
    ('recipe_flour', 'item_flour', 1, 15, 1,
     '{"crop_wheat": 2}'::jsonb, 'windmill', 'items/goods/v1/item_flour.webp', TRUE),

    ('recipe_cornmeal', 'item_cornmeal', 1, 20, 1,
     '{"crop_corn": 2}'::jsonb, 'windmill', 'items/goods/v1/item_cornmeal.webp', TRUE),

    ('recipe_animal_feed', 'item_animal_feed', 2, 10, 1,
     '{"crop_wheat": 1, "crop_carrot": 1}'::jsonb, 'windmill', 'items/goods/v1/item_animal_feed.webp', TRUE),

    ('recipe_pumpkin_bread', 'item_pumpkin_bread', 1, 30, 2,
     '{"crop_pumpkin": 1, "item_flour": 1}'::jsonb, 'windmill', 'items/food/v1/item_pumpkin_bread.webp', TRUE)
ON CONFLICT (recipe_code) DO NOTHING;
