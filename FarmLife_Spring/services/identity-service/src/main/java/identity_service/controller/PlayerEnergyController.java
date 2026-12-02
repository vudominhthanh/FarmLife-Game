package identity_service.controller;

import identity_service.dto.EnergyConsumeRequest;
import identity_service.dto.PlayerEnergyResponse;
import identity_service.service.PlayerEnergyService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.UUID;

@RestController
@RequestMapping("/api/v1/players/{playerId}/energy")
@RequiredArgsConstructor
public class PlayerEnergyController {

    private final PlayerEnergyService energyService;

    @GetMapping
    public ResponseEntity<PlayerEnergyResponse> getEnergy(@PathVariable UUID playerId) {
        return ResponseEntity.ok(energyService.getEnergy(playerId));
    }

    @PostMapping("/consume")
    public ResponseEntity<PlayerEnergyResponse> consumeEnergy(
            @PathVariable UUID playerId,
            @RequestBody(required = false) EnergyConsumeRequest request
    ) {
        double amount = request != null ? request.amount() : 0.0;
        return ResponseEntity.ok(energyService.consumeEnergy(playerId, amount));
    }

    @PostMapping("/sleep")
    public ResponseEntity<PlayerEnergyResponse> sleep(@PathVariable UUID playerId) {
        return ResponseEntity.ok(energyService.sleep(playerId));
    }
}
