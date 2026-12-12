package economy_service.dto;

public record NpcShopOfferResponse(
        String itemCode,
        String itemName,
        String category,
        long buyPrice,
        long sellPrice,
        long basePrice,
        String trend,
        String iconAssetKey,
        int stockRemaining,
        int stockInitial
) {}
