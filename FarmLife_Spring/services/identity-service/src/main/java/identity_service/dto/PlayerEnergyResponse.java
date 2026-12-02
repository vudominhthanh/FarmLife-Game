package identity_service.dto;

import java.time.Instant;

public record PlayerEnergyResponse(
        double currentEnergy,
        double maxEnergy,
        boolean canSleep,
        boolean autoRecoveredByInactivity,
        Instant lastActiveAt
) {}
