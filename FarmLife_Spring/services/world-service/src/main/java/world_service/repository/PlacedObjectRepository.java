package world_service.repository;

import jakarta.persistence.LockModeType;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Lock;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import world_service.entity.PlacedObject;
import world_service.entity.enums.ObjectType;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface PlacedObjectRepository extends JpaRepository<PlacedObject, UUID> {
    List<PlacedObject> findAllByFarm_FarmId(UUID farmId);
    List<PlacedObject> findAllByFarm_FarmIdAndObjectType(UUID farmId, ObjectType objectType);

    @Lock(LockModeType.PESSIMISTIC_WRITE)
    @Query("SELECT p FROM PlacedObject p WHERE p.objectId = :objectId")
    Optional<PlacedObject> findByIdForUpdate(@Param("objectId") UUID objectId);
}
