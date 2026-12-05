package identity_service.dto;

import java.time.Instant;
import java.util.Map;
import java.util.UUID;

public record PlayerSettingsResponse(
        UUID playerId,
        String language,
        Short musicVolume,
        Short sfxVolume,
        Map<String, Object> notifications,
        Map<String, Object> privacy,
        Long version,
        Instant updatedAt
) {}
