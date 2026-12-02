package economy_service.service;

import economy_service.dto.ClaimMailboxResponse;
import economy_service.dto.MailboxItemResponse;

import java.util.List;
import java.util.UUID;

public interface MailboxService {
    List<MailboxItemResponse> getMailbox(UUID playerId);
    ClaimMailboxResponse claimMailboxItem(UUID playerId, UUID mailId);
    List<ClaimMailboxResponse> claimAll(UUID playerId);
}
