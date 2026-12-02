package identity_service.service;

import identity_service.dto.CustomizationResponse;
import identity_service.dto.UpdateCustomizationRequest;

import java.util.UUID;

public interface CustomizationService {
    CustomizationResponse getCustomization(UUID playerId);
    CustomizationResponse updateCustomization(UUID playerId, UpdateCustomizationRequest request);
    void updateCustomAvatarKey(UUID playerId, String assetKey);
}
