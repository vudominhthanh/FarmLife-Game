ALTER TABLE world.plots
    ADD COLUMN soil_state VARCHAR(20) NOT NULL DEFAULT 'EMPTY',
    ADD COLUMN last_watered_at TIMESTAMPTZ,
    ADD COLUMN version BIGINT NOT NULL DEFAULT 0;

ALTER TABLE world.plots
    ADD CONSTRAINT ck_plots_soil_state
        CHECK (soil_state IN ('EMPTY', 'TILLED', 'WATERED'));

UPDATE world.plots p
SET soil_state = CASE WHEN ap.is_watered THEN 'WATERED' ELSE 'TILLED' END,
    last_watered_at = ap.last_watered_at
FROM world.active_plantings ap
WHERE ap.plot_id = p.plot_id;