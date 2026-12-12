CREATE TABLE IF NOT EXISTS economy.npc_merchant_stock (
    bucket          BIGINT      NOT NULL,
    item_code       VARCHAR(50) NOT NULL REFERENCES economy.items_catalog(item_code),
    initial_stock   INTEGER     NOT NULL CHECK (initial_stock >= 0),
    sold_quantity   INTEGER     NOT NULL DEFAULT 0 CHECK (sold_quantity >= 0),
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (bucket, item_code),
    CHECK (sold_quantity <= initial_stock)
);

CREATE INDEX IF NOT EXISTS idx_npc_merchant_stock_bucket
    ON economy.npc_merchant_stock(bucket);

-- Seed cũ đều ghi đủ 4 mùa nên lọc mùa không có tác dụng. Gán lại theo nhóm cây.
UPDATE economy.items_catalog
SET metadata = jsonb_set(metadata, '{season}', '"spring,summer"'::jsonb)
WHERE item_code IN ('seed_carrot','seed_strawberry','seed_radish','seed_cabbage',
  'seed_tulip_red','seed_tulip_orange','seed_tulip_yellow','seed_tulip_pink',
  'seed_tulip_purple','seed_tulip_blue','seed_tulip_black',
  'seed_daisy_white','seed_daisy_red','seed_daisy_orange','seed_daisy_yellow',
  'seed_daisy_pink','seed_daisy_purple','seed_daisy_blue','seed_daisy_black');

UPDATE economy.items_catalog
SET metadata = jsonb_set(metadata, '{season}', '"summer,autumn"'::jsonb)
WHERE item_code IN ('seed_tomato','seed_corn','seed_watermelon','seed_eggplant',
  'seed_lavender','seed_marigold','seed_starflower_gold','seed_starflower_cream');

UPDATE economy.items_catalog
SET metadata = jsonb_set(metadata, '{season}', '"autumn,winter"'::jsonb)
WHERE item_code IN ('seed_pumpkin','seed_potato','seed_wheat',
  'seed_rose_red','seed_rose_orange','seed_rose_yellow','seed_rose_pink',
  'seed_rose_purple','seed_rose_blue','seed_rose_black');