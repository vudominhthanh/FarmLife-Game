package identity_service.service;

import identity_service.dto.PlayerSettingsResponse;
import identity_service.dto.UpdateSettingsRequest;

import java.util.UUID;

public interface PlayerSettingService {
    PlayerSettingsResponse getSettings(UUID playerId);
    PlayerSettingsResponse updateSettings(UUID playerId, UpdateSettingsRequest request);
}
