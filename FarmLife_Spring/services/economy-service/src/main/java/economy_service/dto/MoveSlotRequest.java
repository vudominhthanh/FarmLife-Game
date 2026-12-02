package economy_service.dto;

import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.Positive;

public record MoveSlotRequest(
        @Min(0) int fromSlotIndex,
        @Min(0) int toSlotIndex,
        @Positive Integer quantity
) {}
