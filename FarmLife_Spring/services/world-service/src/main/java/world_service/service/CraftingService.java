package world_service.service;

import commonlib.contracts.ReservationResolvedEvent;
import world_service.dto.CraftQueueResponse;
import world_service.dto.CraftRequest;

import java.util.List;
import java.util.UUID;

public interface CraftingService {
    List<CraftQueueResponse> getQueue(UUID farmId, UUID playerId);
    CraftQueueResponse startCraft(UUID farmId, UUID playerId, CraftRequest request);
    CraftQueueResponse collectCraft(UUID farmId, UUID playerId, UUID queueId);
    void handleCraftReservationResolved(ReservationResolvedEvent event);
}
