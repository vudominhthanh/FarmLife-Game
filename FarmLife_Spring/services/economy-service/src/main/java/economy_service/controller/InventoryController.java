package economy_service.controller;

import commonlib.idempotency.Idempotent;
import economy_service.dto.InventoryResponse;
import economy_service.dto.ItemCatalogResponse;
import economy_service.dto.MoveSlotRequest;
import economy_service.service.EconomyInventoryService;
import jakarta.validation.Valid;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;
import java.util.UUID;

@RestController
@RequestMapping("/api/v1/inventory")
@RequiredArgsConstructor
public class InventoryController {

    private final EconomyInventoryService inventoryService;

    @GetMapping("/me")
    public ResponseEntity<InventoryResponse> getMyInventory(@RequestHeader("X-Player-Id") UUID playerId) {
        return ResponseEntity.ok(inventoryService.getInventory(playerId));
    }

    @GetMapping("/catalog")
    public ResponseEntity<List<ItemCatalogResponse>> getCatalog() {
        return ResponseEntity.ok(inventoryService.getCatalog());
    }

    @PostMapping("/move")
    @Idempotent
    public ResponseEntity<InventoryResponse> moveSlot(
            @RequestHeader("X-Player-Id") UUID playerId,
            @Valid @RequestBody MoveSlotRequest request
    ) {
        return ResponseEntity.ok(inventoryService.moveSlot(playerId, request));
    }
}
