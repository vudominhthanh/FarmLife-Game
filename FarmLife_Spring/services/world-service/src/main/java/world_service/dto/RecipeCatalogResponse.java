package world_service.dto;

import java.util.Map;

public record RecipeCatalogResponse(
        String recipeCode,
        String outputItemCode,
        Integer outputQty,
        Integer craftTimeSec,
        Integer requiredLevel,
        Map<String, Object> ingredients,
        String machineType,
        String iconAssetKey
) {}
