package economy_service.dto;

import java.time.Instant;
import java.util.UUID;

public record VillagerOrderResponse(
        UUID orderId,
        String villagerName,
        String npcCode,
        String itemCode,
        String itemName,
        int quantity,
        long unitPrice,
        long totalPrice,
        String dialogue,
        Instant expiresAt
) {}
