package economy_service.repository;

import economy_service.entity.ItemCatalog;
import org.springframework.data.jpa.repository.JpaRepository;

public interface ItemCatalogRepository extends JpaRepository<ItemCatalog, String> {
}
