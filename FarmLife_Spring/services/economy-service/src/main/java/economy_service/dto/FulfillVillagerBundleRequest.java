package economy_service.dto;

import jakarta.validation.Valid;
import jakarta.validation.constraints.NotEmpty;

import java.util.List;
import java.util.UUID;

public record FulfillVillagerBundleRequest(
        UUID bundleId,
        @NotEmpty @Valid List<FulfillVillagerOrderRequest> items
) {}
