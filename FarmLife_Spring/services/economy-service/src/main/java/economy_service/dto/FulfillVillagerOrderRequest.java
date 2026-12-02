package economy_service.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Positive;

public record FulfillVillagerOrderRequest(
        @NotBlank String itemCode,
        @Positive int quantity
) {}
