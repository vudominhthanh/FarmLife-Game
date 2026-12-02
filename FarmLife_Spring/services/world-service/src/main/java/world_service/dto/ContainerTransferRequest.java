package world_service.dto;

import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Positive;

public record ContainerTransferRequest(
        @NotBlank String itemCode,
        @Positive int quantity,
        @Min(0) @Max(100) short quality,
        Integer slotIndex
) {}
