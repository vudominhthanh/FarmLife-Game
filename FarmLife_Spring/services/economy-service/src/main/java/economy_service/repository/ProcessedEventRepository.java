package economy_service.repository;

import economy_service.entity.ProcessedEvent;
import economy_service.entity.ProcessedEvent.ProcessedEventId;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.UUID;

public interface ProcessedEventRepository extends JpaRepository<ProcessedEvent, ProcessedEventId> {
    boolean existsByEventIdAndConsumerGroup(UUID eventId, String consumerGroup);
}
