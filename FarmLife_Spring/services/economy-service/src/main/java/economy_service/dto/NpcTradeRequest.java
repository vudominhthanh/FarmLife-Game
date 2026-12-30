package economy_service.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Positive;

public record NpcTradeRequest(
        @NotBlank String itemCode,
        @Positive int quantity,
        String season
) {}