package economy_service.dto;

import java.util.UUID;

public record WalletBalanceResponse(
        UUID playerId,
        Long gold,
        Long gems,
        Long version
) {}
