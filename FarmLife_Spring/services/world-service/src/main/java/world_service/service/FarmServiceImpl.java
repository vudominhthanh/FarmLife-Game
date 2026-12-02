package world_service.service;

import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import world_service.dto.CropCatalogResponse;
import world_service.dto.FarmResponse;
import world_service.dto.PlotResponse;
import world_service.dto.RecipeCatalogResponse;
import world_service.entity.ActivePlanting;
import world_service.entity.CropCatalog;
import world_service.entity.Farm;
import world_service.entity.FarmPermission;
import world_service.entity.PlacedObject;
import world_service.entity.Plot;
import world_service.entity.RecipeCatalog;
import world_service.entity.enums.ObjectType;
import world_service.entity.enums.PermissionRole;
import world_service.entity.enums.Season;
import world_service.entity.enums.Weather;
import world_service.entity.id.FarmPermissionId;
import world_service.mapper.WorldMapper;
import world_service.repository.ActivePlantingRepository;
import world_service.repository.CropCatalogRepository;
import world_service.repository.FarmPermissionRepository;
import world_service.repository.FarmRepository;
import world_service.repository.PlacedObjectRepository;
import world_service.repository.PlotRepository;
import world_service.repository.RecipeCatalogRepository;

import java.time.OffsetDateTime;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;

@Service
@RequiredArgsConstructor
@Slf4j
public class FarmServiceImpl implements FarmService {

    private final FarmRepository farmRepository;
    private final PlotRepository plotRepository;
    private final ActivePlantingRepository activePlantingRepository;
    private final FarmPermissionRepository farmPermissionRepository;
    private final PlacedObjectRepository placedObjectRepository;
    private final CropCatalogRepository cropCatalogRepository;
    private final RecipeCatalogRepository recipeCatalogRepository;
    private final WorldMapper mapper;

    @Override
    @Transactional(readOnly = true)
    public FarmResponse getFarmByPlayer(UUID playerId) {
        Farm farm = farmRepository.findByPlayerId(playerId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.FARM_NOT_FOUND, "Farm not found for player: " + playerId));
        return mapper.toFarmResponse(farm);
    }

    @Override
    @Transactional(readOnly = true)
    public FarmResponse getFarm(UUID farmId) {
        Farm farm = farmRepository.findById(farmId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.FARM_NOT_FOUND, "Farm not found: " + farmId));
        return mapper.toFarmResponse(farm);
    }

    @Override
    @Transactional
    public Farm createInitialFarmForPlayer(UUID playerId, String farmName) {
        return farmRepository.findByPlayerId(playerId).orElseGet(() -> {
            log.info("Provisioning initial farm for player {}", playerId);
            OffsetDateTime now = OffsetDateTime.now();

            Farm farm = Farm.builder()
                    .playerId(playerId)
                    .name(farmName != null && !farmName.isBlank() ? farmName : "My Farm")
                    .sizeLevel(1)
                    .gridWidth((short) 20)
                    .gridHeight((short) 20)
                    .weather(Weather.SUNNY)
                    .season(Season.SPRING)
                    .version(0L)
                    .createdAt(now)
                    .updatedAt(now)
                    .build();

            Farm savedFarm = farmRepository.save(farm);

            // Create initial 116 garden plots (44 left garden + 72 right garden)
            List<Plot> starterPlots = buildPlotsForCoords(savedFarm, buildStarterGardenCoords());
            plotRepository.saveAll(starterPlots);

            // Grant co-owner permission to owner
            FarmPermission permission = FarmPermission.builder()
                    .id(new FarmPermissionId(savedFarm.getFarmId(), playerId))
                    .farm(savedFarm)
                    .role(PermissionRole.CO_OWNER)
                    .canWater(true)
                    .canHarvest(true)
                    .canBuild(true)
                    .grantedAt(now)
                    .build();
            farmPermissionRepository.save(permission);

            // Seed starter buildings/containers/machines on the farm (disjoint coordinates inside 20x20)
            List<PlacedObject> starterObjects = List.of(
                    PlacedObject.builder()
                            .farm(savedFarm)
                            .objectCode("windmill_basic")
                            .objectType(ObjectType.MACHINE)
                            .originX(2).originY(2).width((short) 2).height((short) 2).direction((short) 0)
                            .maxCapacity(4)
                            .stateMetadata(new HashMap<>(Map.of("machineType", "windmill", "level", 1)))
                            .version(0L).placedAt(now)
                            .build(),
                    PlacedObject.builder()
                            .farm(savedFarm)
                            .objectCode("chest_wood")
                            .objectType(ObjectType.DECORATION)
                            .originX(8).originY(5).width((short) 1).height((short) 1).direction((short) 0)
                            .maxCapacity(24)
                            .stateMetadata(new HashMap<>(Map.of("containerType", "Chest", "items", new ArrayList<>())))
                            .version(0L).placedAt(now)
                            .build(),
                    PlacedObject.builder()
                            .farm(savedFarm)
                            .objectCode("silo_basic")
                            .objectType(ObjectType.BUILDING)
                            .originX(10).originY(2).width((short) 2).height((short) 2).direction((short) 0)
                            .maxCapacity(500)
                            .stateMetadata(new HashMap<>(Map.of("containerType", "Silo", "items", new ArrayList<>())))
                            .version(0L).placedAt(now)
                            .build(),
                    PlacedObject.builder()
                            .farm(savedFarm)
                            .objectCode("storage_barn")
                            .objectType(ObjectType.BUILDING)
                            .originX(13).originY(2).width((short) 3).height((short) 2).direction((short) 0)
                            .maxCapacity(60)
                            .stateMetadata(new HashMap<>(Map.of("containerType", "Storage", "items", new ArrayList<>())))
                            .version(0L).placedAt(now)
                            .build()
            );
            placedObjectRepository.saveAll(starterObjects);

            log.info("Provisioned farm {} with {} starter plots and 4 starter objects for player {}",
                    savedFarm.getFarmId(), starterPlots.size(), playerId);
            return savedFarm;
        });
    }

    @Override
    @Transactional
    public List<PlotResponse> getPlots(UUID farmId) {
        List<Plot> plots = ensureStarterGardenPlotsForExistingFarm(farmId, plotRepository.findAllByFarm_FarmId(farmId));
        return plots.stream()
                .sorted(java.util.Comparator
                        .comparingInt((Plot p) -> p.getCoordX() < 0 ? 0 : 1)
                        .thenComparing(java.util.Comparator.comparingInt((Plot p) -> p.getCoordY()).reversed())
                        .thenComparingInt(Plot::getCoordX))
                .map(p -> {
                    ActivePlanting planting = activePlantingRepository.findByPlot_PlotId(p.getPlotId()).orElse(null);
                    return mapper.toPlotResponse(p, planting);
                })
                .toList();
    }

    private List<Plot> ensureStarterGardenPlotsForExistingFarm(UUID farmId, List<Plot> currentPlots) {
        java.util.Set<String> existingKeys = new java.util.HashSet<>();
        for (Plot p : currentPlots) {
            existingKeys.add(p.getCoordX() + "," + p.getCoordY());
        }

        List<short[]> targetCoords = buildStarterGardenCoords();
        List<short[]> missingCoords = new ArrayList<>();
        for (short[] c : targetCoords) {
            if (!existingKeys.contains(c[0] + "," + c[1])) {
                missingCoords.add(c);
            }
        }
        // Clean up unused legacy/overflow starter coordinates if no active planting exists
        List<Plot> legacyToDelete = new ArrayList<>();
        for (Plot p : currentPlots) {
            int cx = p.getCoordX();
            int cy = p.getCoordY();
            boolean isObsolete = ((cx == 5 || cx == 6) && (cy >= 5 && cy <= 7))
                    || (cx == 14 && (cy >= 1 && cy <= 5));
            if (isObsolete && activePlantingRepository.findByPlot_PlotId(p.getPlotId()).isEmpty()) {
                legacyToDelete.add(p);
            }
        }
        if (missingCoords.isEmpty() && legacyToDelete.isEmpty()) {
            return currentPlots;
        }

        Farm farm = farmRepository.findById(farmId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.FARM_NOT_FOUND, "Farm not found: " + farmId));

        if (!legacyToDelete.isEmpty()) {
            plotRepository.deleteAll(legacyToDelete);
        }

        if (!missingCoords.isEmpty()) {
            List<Plot> added = buildPlotsForCoords(farm, missingCoords);
            plotRepository.saveAll(added);
        }
        return plotRepository.findAllByFarm_FarmId(farmId);
    }

    private static List<Plot> buildPlotsForCoords(Farm farm, List<short[]> coords) {
        List<Plot> list = new ArrayList<>(coords.size());
        for (short[] c : coords) {
            list.add(Plot.builder()
                    .farm(farm)
                    .coordX(c[0])
                    .coordY(c[1])
                    .soilQuality((short) 100)
                    .terrainType("soil")
                    .locked(false)
                    .build());
        }
        return list;
    }

    private static List<short[]> buildStarterGardenCoords() {
        List<short[]> coords = new ArrayList<>(116);
        // Left fenced garden bed (44 plots)
        for (short y = -3; y >= -6; y--) {
            for (short x = -15; x <= -9; x++) {
                coords.add(new short[]{x, y});
            }
        }
        for (short x = -13; x <= -9; x++) {
            coords.add(new short[]{x, (short) -7});
        }
        for (short x = -13; x <= -3; x++) {
            coords.add(new short[]{x, (short) -8});
        }

        // Right fenced garden bed (72 plots)
        for (short y = 5; y >= 1; y--) {
            for (short x = 7; x <= 13; x++) {
                coords.add(new short[]{x, y});
            }
        }
        for (short y = 0; y >= -3; y--) {
            for (short x = 7; x <= 11; x++) {
                coords.add(new short[]{x, y});
            }
        }
        for (short x = 2; x <= 10; x++) {
            coords.add(new short[]{x, (short) -4});
        }
        for (short x = 2; x <= 9; x++) {
            coords.add(new short[]{x, (short) -5});
        }
        return coords;
    }

    @Override
    @Transactional(readOnly = true)
    public List<CropCatalogResponse> getCropsCatalog() {
        return cropCatalogRepository.findAllByActiveTrue().stream()
                .map(c -> new CropCatalogResponse(
                        c.getCropCode(),
                        c.getSeedItemCode(),
                        c.getHarvestItemCode(),
                        c.getName(),
                        c.getStageDurations() != null ? Arrays.asList(c.getStageDurations()) : List.of(),
                        c.getRegrowSec(),
                        c.getMinYield(),
                        c.getMaxYield(),
                        c.getAllowedSeasons() != null ? Arrays.asList(c.getAllowedSeasons()) : List.of(),
                        c.getSpriteAssetKeys() != null ? Arrays.asList(c.getSpriteAssetKeys()) : List.of()
                ))
                .toList();
    }

    @Override
    @Transactional(readOnly = true)
    public List<RecipeCatalogResponse> getRecipesCatalog() {
        return recipeCatalogRepository.findAllByActiveTrue().stream()
                .map(r -> new RecipeCatalogResponse(
                        r.getRecipeCode(),
                        r.getOutputItemCode(),
                        r.getOutputQty(),
                        r.getCraftTimeSec(),
                        r.getRequiredLevel(),
                        r.getIngredients(),
                        r.getMachineType(),
                        r.getIconAssetKey()
                ))
                .toList();
    }
}
