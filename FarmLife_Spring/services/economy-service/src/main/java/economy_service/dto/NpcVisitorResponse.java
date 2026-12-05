package economy_service.dto;

import java.time.Instant;

public record NpcVisitorResponse(
        String visitorRole,
        String npcCode,
        String npcName,
        String greeting,
        long bucketIndex,
        long remainingSeconds,
        Instant expiresAt,
        boolean present,
        Instant nextWindowAt,
        long secondsUntilNextWindow
) {}
