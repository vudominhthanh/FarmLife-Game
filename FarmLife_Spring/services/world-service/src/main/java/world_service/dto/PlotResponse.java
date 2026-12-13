package world_service.dto;

import java.util.UUID;
import java.time.OffsetDateTime;

public record PlotResponse(
        UUID plotId,
        UUID farmId,
        Short coordX,
        Short coordY,
        Short soilQuality,
        String terrainType,
        boolean locked,
        String soilState,
        OffsetDateTime lastWateredAt,
        ActivePlantingResponse activePlanting
) {}
