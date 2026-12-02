package economy_service.dto;

public record NpcTradeResponse(
        String action,
        String itemCode,
        int quantity,
        long unitPrice,
        long totalPrice,
        long balanceAfter
) {}
