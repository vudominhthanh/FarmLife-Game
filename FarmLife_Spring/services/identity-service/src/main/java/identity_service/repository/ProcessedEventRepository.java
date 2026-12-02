package identity_service.repository;

import identity_service.entity.ProcessedEvent;
import identity_service.entity.ProcessedEventId;
import org.springframework.data.jpa.repository.JpaRepository;

public interface ProcessedEventRepository extends JpaRepository<ProcessedEvent, ProcessedEventId> {}
