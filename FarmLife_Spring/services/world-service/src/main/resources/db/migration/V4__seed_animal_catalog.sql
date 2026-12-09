INSERT INTO world.animal_types_catalog (
    animal_type_code, name, mature_sec, product_item_code, product_interval_sec,
    feed_item_code, feed_amount_per_day, housing_required, sprite_asset_keys, is_active
) VALUES
    ('chicken', 'Gà', 60, 'product_egg', 300, 'item_animal_feed', 1, TRUE, ARRAY['animals/chicken/v1/idle.webp'], TRUE),
    ('cow', 'Bò', 300, 'product_milk', 600, 'item_animal_feed', 1, TRUE, ARRAY['animals/cow/v1/idle.webp'], TRUE)
ON CONFLICT (animal_type_code) DO UPDATE SET
    name = EXCLUDED.name,
    mature_sec = EXCLUDED.mature_sec,
    product_item_code = EXCLUDED.product_item_code,
    product_interval_sec = EXCLUDED.product_interval_sec,
    feed_item_code = EXCLUDED.feed_item_code,
    feed_amount_per_day = EXCLUDED.feed_amount_per_day,
    housing_required = EXCLUDED.housing_required,
    is_active = TRUE;