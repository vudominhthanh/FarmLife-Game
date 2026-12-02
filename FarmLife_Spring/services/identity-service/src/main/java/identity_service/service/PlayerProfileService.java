package identity_service.service;

import identity_service.dto.PlayerProfileResponse;
import identity_service.dto.UpdateProfileRequest;

import java.util.UUID;

public interface PlayerProfileService {
    PlayerProfileResponse getProfile(UUID playerId);
    PlayerProfileResponse updateProfile(UUID playerId, UpdateProfileRequest request);
    PlayerProfileResponse addXp(UUID playerId, long xp);
}
