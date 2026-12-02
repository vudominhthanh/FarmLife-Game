package identity_service.service;

import identity_service.dto.DeviceResponse;
import identity_service.dto.RegisterDeviceRequest;

import java.util.List;
import java.util.UUID;

public interface DeviceService {
    List<DeviceResponse> getDevices(UUID playerId);
    DeviceResponse registerDevice(UUID playerId, RegisterDeviceRequest request);
    void removeDevice(UUID playerId, String deviceId);
}
