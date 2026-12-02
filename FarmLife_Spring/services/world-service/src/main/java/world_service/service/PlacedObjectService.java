package world_service.service;

import commonlib.contracts.ReservationResolvedEvent;
import world_service.dto.ContainerStateRequest;
import world_service.dto.ContainerTransferRequest;
import world_service.dto.PlacedObjectRequest;
import world_service.dto.PlacedObjectResponse;

import java.util.List;
import java.util.UUID;

public interface PlacedObjectService {
    List<PlacedObjectResponse> getObjects(UUID farmId);
    PlacedObjectResponse placeObject(UUID farmId, UUID playerId, PlacedObjectRequest request);
    PlacedObjectResponse updateObjectState(UUID farmId, UUID objectId, UUID playerId, ContainerStateRequest request);
    PlacedObjectResponse depositToContainer(UUID farmId, UUID objectId, UUID playerId, ContainerTransferRequest request);
    PlacedObjectResponse withdrawFromContainer(UUID farmId, UUID objectId, UUID playerId, ContainerTransferRequest request);
    void handleContainerReservationResolved(ReservationResolvedEvent event);
    void removeObject(UUID farmId, UUID objectId, UUID playerId);
}
