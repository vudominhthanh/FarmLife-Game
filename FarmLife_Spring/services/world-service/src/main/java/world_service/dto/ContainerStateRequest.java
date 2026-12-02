package world_service.dto;

import jakarta.validation.constraints.NotNull;

import java.util.Map;

public record ContainerStateRequest(
        @NotNull Map<String, Object> stateMetadata
) {}
