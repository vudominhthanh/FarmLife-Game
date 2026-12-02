-- ============================================================================
-- FarmLife V6.1 · Economy Catalog & Dynamic Market Ticker Seed Data
-- ============================================================================

INSERT INTO economy.items_catalog (
    item_code, name, category, stackable, max_stack, base_value, rarity, metadata, icon_asset_key, is_tradable, is_active
) VALUES
    -- Starter Tools (non-tradable)
    ('tool_hoe', 'Cuốc đất', 'TOOL', FALSE, 1, 0, 'COMMON', '{"toolType":"HOE","energyCost":2}'::jsonb, 'items/tools/v1/hoe.webp', FALSE, TRUE),
    ('tool_watering_can', 'Bình tưới nước', 'TOOL', FALSE, 1, 0, 'COMMON', '{"toolType":"WATERING_CAN","energyCost":1}'::jsonb, 'items/tools/v1/watering_can.webp', FALSE, TRUE),
    ('tool_sickle', 'Liềm thu hoạch', 'TOOL', FALSE, 1, 0, 'COMMON', '{"toolType":"SICKLE","energyCost":1}'::jsonb, 'items/tools/v1/sickle.webp', FALSE, TRUE),

    -- Seeds
    ('seed_wheat', 'Hạt giống Lúa mì', 'SEED', TRUE, 999, 10, 'COMMON', '{"cropCode":"crop_wheat","season":"spring,summer,autumn"}'::jsonb, 'items/seeds/v1/seed_wheat.webp', TRUE, TRUE),
    ('seed_carrot', 'Hạt giống Cà rốt', 'SEED', TRUE, 999, 15, 'COMMON', '{"cropCode":"crop_carrot","season":"spring,autumn"}'::jsonb, 'items/seeds/v1/seed_carrot.webp', TRUE, TRUE),
    ('seed_corn', 'Hạt giống Ngô', 'SEED', TRUE, 999, 20, 'COMMON', '{"cropCode":"crop_corn","season":"summer,autumn"}'::jsonb, 'items/seeds/v1/seed_corn.webp', TRUE, TRUE),
    ('seed_tomato', 'Hạt giống Cà chua', 'SEED', TRUE, 999, 25, 'UNCOMMON', '{"cropCode":"crop_tomato","season":"spring,summer"}'::jsonb, 'items/seeds/v1/seed_tomato.webp', TRUE, TRUE),
    ('seed_pumpkin', 'Hạt giống Bí ngô', 'SEED', TRUE, 999, 35, 'UNCOMMON', '{"cropCode":"crop_pumpkin","season":"autumn,spring"}'::jsonb, 'items/seeds/v1/seed_pumpkin.webp', TRUE, TRUE),
    ('seed_strawberry', 'Hạt giống Dâu tây', 'SEED', TRUE, 999, 50, 'RARE', '{"cropCode":"crop_strawberry","season":"spring,summer"}'::jsonb, 'items/seeds/v1/seed_strawberry.webp', TRUE, TRUE),

    -- Harvested Crops
    ('crop_wheat', 'Lúa mì vàng', 'CROP', TRUE, 999, 25, 'COMMON', '{"perishable":true}'::jsonb, 'items/crops/v1/crop_wheat.webp', TRUE, TRUE),
    ('crop_carrot', 'Cà rốt tươi', 'CROP', TRUE, 999, 35, 'COMMON', '{"perishable":true}'::jsonb, 'items/crops/v1/crop_carrot.webp', TRUE, TRUE),
    ('crop_corn', 'Bắp ngô ngọt', 'CROP', TRUE, 999, 45, 'COMMON', '{"perishable":true}'::jsonb, 'items/crops/v1/crop_corn.webp', TRUE, TRUE),
    ('crop_tomato', 'Cà chua chín', 'CROP', TRUE, 999, 55, 'UNCOMMON', '{"perishable":true}'::jsonb, 'items/crops/v1/crop_tomato.webp', TRUE, TRUE),
    ('crop_pumpkin', 'Bí ngô khổng lồ', 'CROP', TRUE, 999, 85, 'UNCOMMON', '{"perishable":true}'::jsonb, 'items/crops/v1/crop_pumpkin.webp', TRUE, TRUE),
    ('crop_strawberry', 'Dâu tây mọng', 'CROP', TRUE, 999, 120, 'RARE', '{"perishable":true}'::jsonb, 'items/crops/v1/crop_strawberry.webp', TRUE, TRUE),

    -- Windmill Processed Goods & Farm Products
    ('item_flour', 'Bột mì tinh khiết', 'MATERIAL', TRUE, 999, 75, 'UNCOMMON', '{"craftedIn":"windmill"}'::jsonb, 'items/goods/v1/item_flour.webp', TRUE, TRUE),
    ('item_cornmeal', 'Bột ngô mịn', 'MATERIAL', TRUE, 999, 110, 'UNCOMMON', '{"craftedIn":"windmill"}'::jsonb, 'items/goods/v1/item_cornmeal.webp', TRUE, TRUE),
    ('item_animal_feed', 'Thức ăn gia súc', 'MATERIAL', TRUE, 999, 40, 'COMMON', '{"craftedIn":"windmill"}'::jsonb, 'items/goods/v1/item_animal_feed.webp', TRUE, TRUE),
    ('item_pumpkin_bread', 'Bánh mì bí ngô', 'FOOD', TRUE, 99, 180, 'RARE', '{"energyRestore":35,"craftedIn":"windmill"}'::jsonb, 'items/food/v1/item_pumpkin_bread.webp', TRUE, TRUE),
    ('product_egg', 'Trứng gà tươi', 'FOOD', TRUE, 99, 30, 'COMMON', '{"energyRestore":10}'::jsonb, 'items/goods/v1/product_egg.webp', TRUE, TRUE),
    ('product_milk', 'Sữa bò tươi', 'FOOD', TRUE, 99, 45, 'COMMON', '{"energyRestore":15}'::jsonb, 'items/goods/v1/product_milk.webp', TRUE, TRUE)
ON CONFLICT (item_code) DO NOTHING;

INSERT INTO economy.market_tickers (
    item_code, base_price, min_price, max_price, current_price,
    supply_volume_24h, demand_volume_24h, volatility_factor, ai_state, version
) VALUES
    ('seed_wheat', 10, 5, 25, 10, 100, 120, 0.0500, '{"trend":"STABLE"}'::jsonb, 0),
    ('seed_carrot', 15, 8, 35, 15, 90, 100, 0.0500, '{"trend":"STABLE"}'::jsonb, 0),
    ('seed_corn', 20, 10, 45, 20, 80, 95, 0.0600, '{"trend":"STABLE"}'::jsonb, 0),
    ('seed_tomato', 25, 12, 60, 25, 65, 85, 0.0700, '{"trend":"UP"}'::jsonb, 0),
    ('seed_pumpkin', 35, 18, 80, 35, 50, 75, 0.0800, '{"trend":"UP"}'::jsonb, 0),
    ('seed_strawberry', 50, 25, 120, 50, 30, 60, 0.1000, '{"trend":"HOT"}'::jsonb, 0),

    ('crop_wheat', 25, 12, 60, 28, 140, 180, 0.0600, '{"trend":"UP"}'::jsonb, 0),
    ('crop_carrot', 35, 18, 80, 38, 110, 140, 0.0700, '{"trend":"UP"}'::jsonb, 0),
    ('crop_corn', 45, 22, 100, 45, 90, 95, 0.0700, '{"trend":"STABLE"}'::jsonb, 0),
    ('crop_tomato', 55, 28, 125, 60, 70, 105, 0.0800, '{"trend":"UP"}'::jsonb, 0),
    ('crop_pumpkin', 85, 45, 190, 92, 55, 90, 0.0900, '{"trend":"HOT"}'::jsonb, 0),
    ('crop_strawberry', 120, 65, 260, 130, 35, 80, 0.1000, '{"trend":"HOT"}'::jsonb, 0),

    ('item_flour', 75, 40, 160, 80, 40, 70, 0.0800, '{"trend":"UP"}'::jsonb, 0),
    ('item_cornmeal', 110, 60, 220, 115, 25, 50, 0.0800, '{"trend":"STABLE"}'::jsonb, 0),
    ('item_animal_feed', 40, 20, 90, 42, 70, 90, 0.0600, '{"trend":"STABLE"}'::jsonb, 0),
    ('item_pumpkin_bread', 180, 95, 350, 195, 15, 45, 0.1000, '{"trend":"HOT"}'::jsonb, 0),
    ('product_egg', 30, 15, 70, 32, 85, 100, 0.0500, '{"trend":"STABLE"}'::jsonb, 0),
    ('product_milk', 45, 22, 100, 48, 65, 85, 0.0600, '{"trend":"STABLE"}'::jsonb, 0)
ON CONFLICT (item_code) DO NOTHING;
