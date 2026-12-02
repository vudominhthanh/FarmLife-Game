package world_service.dto;

import java.util.List;

public record CropCatalogResponse(
        String cropCode,
        String seedItemCode,
        String harvestItemCode,
        String name,
        List<Integer> stageDurations,
        Integer regrowSec,
        Integer minYield,
        Integer maxYield,
        List<String> allowedSeasons,
        List<String> spriteAssetKeys
) {}
