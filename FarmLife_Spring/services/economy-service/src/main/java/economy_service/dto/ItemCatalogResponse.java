package economy_service.dto;

public record ItemCatalogResponse(
        String itemCode,
        String name,
        String category,
        boolean stackable,
        int maxStack,
        long baseValue,
        String rarity,
        String iconAssetKey,
        boolean isTradable
) {}
