package economy_service.repository;

import economy_service.entity.InventoryItem;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.UUID;

public interface InventoryItemRepository extends JpaRepository<InventoryItem, UUID> {
    List<InventoryItem> findByInventoryIdOrderBySlotIndexAsc(UUID inventoryId);
}
