package world_service.controller;

import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;
import world_service.dto.AnimalResponse;
import world_service.dto.CollectProductResponse;
import world_service.service.AnimalService;
import jakarta.validation.Valid;
import world_service.dto.BuyAnimalRequest;

import java.util.List;
import java.util.UUID;

@RestController
@RequestMapping("/api/v1/farms/{farmId}/animals")
@RequiredArgsConstructor
public class AnimalController {

    private final AnimalService animalService;

    @GetMapping
    public ResponseEntity<List<AnimalResponse>> getAnimals(
            @PathVariable UUID farmId,
            @RequestHeader("X-Player-Id") UUID playerId
    ) {
        return ResponseEntity.ok(animalService.getAnimals(farmId, playerId));
    }

    @PostMapping("/buy")
    public ResponseEntity<AnimalResponse> buyAnimal(
            @PathVariable UUID farmId,
            @Valid @RequestBody BuyAnimalRequest request,
            @RequestHeader("X-Player-Id") UUID playerId
    ) {
        return ResponseEntity.ok(animalService.buyAnimal(farmId, request.animalTypeCode(), playerId));
    }

    @PostMapping("/housing/{animalTypeCode}/feed-all")
    public ResponseEntity<List<AnimalResponse>> feedHousing(
            @PathVariable UUID farmId,
            @PathVariable String animalTypeCode,
            @RequestHeader("X-Player-Id") UUID playerId
    ) {
        return ResponseEntity.ok(animalService.feedHousing(farmId, animalTypeCode, playerId));
    }

    @PostMapping("/{animalId}/feed")
    public ResponseEntity<AnimalResponse> feedAnimal(
            @PathVariable UUID farmId,
            @PathVariable UUID animalId,
            @RequestHeader("X-Player-Id") UUID playerId
    ) {
        return ResponseEntity.ok(animalService.feedAnimal(farmId, animalId, playerId));
    }

    @PostMapping("/{animalId}/collect")
    public ResponseEntity<CollectProductResponse> collectProduct(
            @PathVariable UUID farmId,
            @PathVariable UUID animalId,
            @RequestHeader("X-Player-Id") UUID playerId
    ) {
        return ResponseEntity.ok(animalService.collectProduct(farmId, animalId, playerId));
    }
}
