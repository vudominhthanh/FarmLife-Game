package world_service.service;

import commonlib.contracts.ItemQuantity;
import commonlib.contracts.ItemReserveRequestedEvent;
import commonlib.contracts.KafkaTopics;
import commonlib.contracts.ReservationResolvedEvent;
import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;
import world_service.dto.AnimalResponse;
import world_service.dto.CollectProductResponse;
import world_service.entity.Animal;
import world_service.entity.AnimalTypeCatalog;
import world_service.entity.OutboxEvent;
import world_service.entity.enums.OutboxStatus;
import world_service.mapper.WorldMapper;
import world_service.repository.AnimalRepository;
import world_service.repository.OutboxEventRepository;
import world_service.entity.Farm;
import world_service.entity.PlacedObject;
import world_service.entity.enums.AnimalStage;
import world_service.entity.enums.ObjectType;
import world_service.repository.AnimalTypeCatalogRepository;
import world_service.repository.FarmRepository;
import world_service.repository.PlacedObjectRepository;
import java.util.HashMap;

import java.time.Instant;
import java.time.OffsetDateTime;
import java.util.*;

@Service
@RequiredArgsConstructor
@Slf4j
public class AnimalServiceImpl implements AnimalService {

    private final AnimalRepository animalRepository;
    private final OutboxEventRepository outboxEventRepository;
    private final WorldMapper mapper;
    private final ObjectMapper objectMapper;

    private final AnimalTypeCatalogRepository animalTypeCatalogRepository;
    private final FarmRepository farmRepository;
    private final PlacedObjectRepository placedObjectRepository;

    private record HousingSpec(int price, int capacity, String objectCode, int originX, int originY, String namePrefix) {
    }

    private HousingSpec specFor(String animalTypeCode) {
        return switch (animalTypeCode) {
            case "chicken" -> new HousingSpec(100, 6, "chicken_coop", 100, 100, "Gà");
            case "cow" -> new HousingSpec(500, 4, "cow_barn", 110, 100, "Bò");
            default -> throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Unsupported animal type: " + animalTypeCode);
        };
    }

    @Override
    @Transactional(readOnly = true)
    public List<AnimalResponse> getAnimals(UUID farmId, UUID playerId) {
        return animalRepository.findAllByPlayerId(playerId)
                .stream()
                .map(mapper::toAnimalResponse)
                .toList();
    }

    @Override
    @Transactional
    public AnimalResponse buyAnimal(UUID farmId, String animalTypeCode, UUID playerId) {
        HousingSpec spec = specFor(animalTypeCode);
        Farm farm = farmRepository.findById(farmId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Farm not found: " + farmId));
        if (!farm.getPlayerId().equals(playerId)) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Farm does not belong to player");
        }
        AnimalTypeCatalog type = animalTypeCatalogRepository.findById(animalTypeCode)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Animal type not seeded: " + animalTypeCode));
        PlacedObject housing = placedObjectRepository.findAllByFarm_FarmId(farmId).stream()
                .filter(o -> spec.objectCode().equals(o.getObjectCode()))
                .findFirst()
                .orElseGet(() -> placedObjectRepository.save(PlacedObject.builder()
                        .farm(farm)
                        .objectCode(spec.objectCode())
                        .objectType(ObjectType.BUILDING)
                        .originX(spec.originX())
                        .originY(spec.originY())
                        .width((short) 1)
                        .height((short) 1)
                        .direction((short) 0)
                        .maxCapacity(spec.capacity())
                        .stateMetadata(new HashMap<>())
                        .version(0L)
                        .build()));
        long current = animalRepository.countByHousing_ObjectId(housing.getObjectId());
        if (current >= spec.capacity()) {
            throw new BusinessException(CommonErrorCode.CONFLICT, "Housing is full: " + spec.objectCode());
        }
        UUID reservationId = UUID.randomUUID();
        Animal animal = animalRepository.save(Animal.builder()
                .playerId(playerId)
                .housing(housing)
                .animalType(type)
                .name(spec.namePrefix() + " " + (current + 1))
                .ageSec(0L)
                .hunger((short) 50)
                .happiness((short) 50)
                .stage(AnimalStage.ADULT)
                .feedingReservationId(reservationId)
                .version(0L)
                .build());
        enqueueReserve(reservationId, playerId, "BUY_ANIMAL", animal.getAnimalId(),
                List.of(new ItemQuantity("coin", spec.price())));
        return mapper.toAnimalResponse(animal);
    }

    @Override
    @Transactional
    public List<AnimalResponse> feedHousing(UUID farmId, String animalTypeCode, UUID playerId) {
        specFor(animalTypeCode);
        List<Animal> animals = animalRepository.findAllByPlayerIdAndAnimalType_AnimalTypeCode(playerId, animalTypeCode);
        if (animals.isEmpty()) {
            throw new BusinessException(CommonErrorCode.ANIMAL_NOT_FOUND, "No animals in housing: " + animalTypeCode);
        }
        AnimalTypeCatalog type = animals.get(0).getAnimalType();
        String feedItem = type.getFeedItemCode() != null ? type.getFeedItemCode() : "item_animal_feed";
        int feedQty = (type.getFeedAmountPerDay() != null ? type.getFeedAmountPerDay() : 1) * animals.size();
        UUID reservationId = UUID.randomUUID();
        for (Animal animal : animals) {
            animal.setFeedingReservationId(reservationId);
            animalRepository.save(animal);
        }
        enqueueReserve(reservationId, playerId, "FEED_ANIMAL_HOUSING", animals.get(0).getHousing().getObjectId(),
                List.of(new ItemQuantity(feedItem, feedQty)));
        return animals.stream().map(mapper::toAnimalResponse).toList();
    }

    @Override
    @Transactional
    public AnimalResponse feedAnimal(UUID farmId, UUID animalId, UUID playerId) {
        Animal animal = animalRepository.findById(animalId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.ANIMAL_NOT_FOUND, "Animal not found: " + animalId));

        AnimalTypeCatalog type = animal.getAnimalType();
        if (type == null) {
            throw new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Animal type catalog missing");
        }

        UUID reservationId = UUID.randomUUID();
        animal.setFeedingReservationId(reservationId);
        animalRepository.save(animal);

        String feedItem = type.getFeedItemCode() != null ? type.getFeedItemCode() : "item_animal_feed";
        int feedQty = type.getFeedAmountPerDay() != null ? type.getFeedAmountPerDay() : 1;

        UUID eventId = UUID.randomUUID();
        ItemReserveRequestedEvent reserveEvent = new ItemReserveRequestedEvent(
                eventId,
                reservationId,
                playerId,
                "FEED_ANIMAL",
                animalId,
                List.of(new ItemQuantity(feedItem, feedQty)),
                Instant.now()
        );

        Map<String, Object> payload = objectMapper.convertValue(reserveEvent, new TypeReference<Map<String, Object>>() {});
        OutboxEvent outboxEvent = OutboxEvent.builder()
                .eventId(eventId)
                .aggregateType("ANIMAL")
                .aggregateId(animalId.toString())
                .eventType(KafkaTopics.ITEM_RESERVE_REQUESTED)
                .payload(payload)
                .status(OutboxStatus.PENDING)
                .retryCount((short) 0)
                .createdAt(OffsetDateTime.now())
                .build();
        outboxEventRepository.save(outboxEvent);

        log.info("Requested feed reservation {} for animal {}", reservationId, animalId);
        return mapper.toAnimalResponse(animal);
    }

    @Override
    @Transactional
    public void handleFeedingReservationResolved(ReservationResolvedEvent event) {
        List<Animal> animals = animalRepository.findAllByFeedingReservationId(event.reservationId());
        if (animals.isEmpty()) return;
        if ("BUY_ANIMAL".equals(event.reason())) {
            if (event.success()) {
                for (Animal animal : animals) {
                    animal.setFeedingReservationId(null);
                    animalRepository.save(animal);
                }
            } else {
                animalRepository.deleteAll(animals);
                log.warn("Buy animal reservation failed, removed pending animals: {}", event.failureReason());
            }
            return;
        }
        if (event.success()) {
            OffsetDateTime now = OffsetDateTime.now();
            for (Animal animal : animals) {
                animal.setHunger((short) 100);
                animal.setHappiness((short) Math.min(100, animal.getHappiness() + 10));
                animal.setLastFedAt(now);
                int intervalSec = animal.getAnimalType().getProductIntervalSec() != null
                        ? animal.getAnimalType().getProductIntervalSec() : 300;
                animal.setLastProductAt(now.plusSeconds(intervalSec));
                animal.setFeedingReservationId(null);
                animalRepository.save(animal);
            }
        } else {
            for (Animal animal : animals) {
                animal.setFeedingReservationId(null);
                animalRepository.save(animal);
            }
            log.warn("Feed reservation failed: {}", event.failureReason());
        }
    }

    @Override
    @Transactional
    public CollectProductResponse collectProduct(UUID farmId, UUID animalId, UUID playerId) {
        Animal animal = animalRepository.findById(animalId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.ANIMAL_NOT_FOUND, "Animal not found: " + animalId));

        OffsetDateTime now = OffsetDateTime.now();
        if (animal.getLastProductAt() == null || now.isBefore(animal.getLastProductAt())) {
            throw new BusinessException(CommonErrorCode.ANIMAL_NOT_READY_FOR_PRODUCT, "Animal product is not ready yet");
        }

        AnimalTypeCatalog type = animal.getAnimalType();
        String productCode = type.getProductItemCode() != null ? type.getProductItemCode() : "product_egg";
        int expReward = 15;

        // Reset next product time
        int intervalSec = type.getProductIntervalSec() != null ? type.getProductIntervalSec() : 300;
        animal.setLastProductAt(now.plusSeconds(intervalSec));
        animalRepository.save(animal);

        log.info("Collected product {} from animal {}", productCode, animalId);

        UUID eventId = UUID.randomUUID();
        Map<String, Object> payload = new HashMap<>();
        payload.put("eventId", eventId.toString());
        payload.put("playerId", playerId.toString());
        payload.put("itemCode", productCode);
        payload.put("quantity", 1);
        payload.put("quality", 100);
        payload.put("reason", "ANIMAL_COLLECT");
        payload.put("refId", animalId.toString());
        outboxEventRepository.save(OutboxEvent.builder()
                .eventId(eventId)
                .aggregateType("ANIMAL")
                .aggregateId(animalId.toString())
                .eventType("farmlife.world.item-granted.v1")
                .payload(payload)
                .status(OutboxStatus.PENDING)
                .retryCount((short) 0)
                .createdAt(now)
                .build());

        return new CollectProductResponse(animalId, productCode, 1, expReward);
    }

    private void enqueueReserve(UUID reservationId, UUID playerId, String reason, UUID refId, List<ItemQuantity> items) {
        UUID eventId = UUID.randomUUID();
        ItemReserveRequestedEvent reserveEvent = new ItemReserveRequestedEvent(
                eventId, reservationId, playerId, reason, refId, items, Instant.now());
        Map<String, Object> payload = objectMapper.convertValue(reserveEvent, new TypeReference<Map<String, Object>>() {
        });
        outboxEventRepository.save(OutboxEvent.builder()
                .eventId(eventId)
                .aggregateType("ANIMAL")
                .aggregateId(refId.toString())
                .eventType(KafkaTopics.ITEM_RESERVE_REQUESTED)
                .payload(payload)
                .status(OutboxStatus.PENDING)
                .retryCount((short) 0)
                .createdAt(OffsetDateTime.now())
                .build());
    }
}
