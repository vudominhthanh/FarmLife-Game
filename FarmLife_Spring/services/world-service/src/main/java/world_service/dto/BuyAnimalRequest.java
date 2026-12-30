package world_service.dto;

import jakarta.validation.constraints.NotBlank;

public record BuyAnimalRequest(
        @NotBlank String animalTypeCode
) {
}