package economy_service.service;

import economy_service.dto.WalletBalanceResponse;

import java.util.UUID;

public interface WalletService {
    WalletBalanceResponse getWallet(UUID playerId);
    void addGold(UUID playerId, long amount, String reason);

    boolean spendGold(UUID playerId, long amount, String reason);
}
