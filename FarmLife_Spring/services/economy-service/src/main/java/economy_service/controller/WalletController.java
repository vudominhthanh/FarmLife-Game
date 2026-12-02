package economy_service.controller;

import economy_service.dto.WalletBalanceResponse;
import economy_service.service.WalletService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.UUID;

@RestController
@RequestMapping("/api/v1/wallets")
@RequiredArgsConstructor
public class WalletController {

    private final WalletService walletService;

    @GetMapping("/me")
    public ResponseEntity<WalletBalanceResponse> getMyWallet(@RequestHeader("X-Player-Id") UUID playerId) {
        return ResponseEntity.ok(walletService.getWallet(playerId));
    }
}
