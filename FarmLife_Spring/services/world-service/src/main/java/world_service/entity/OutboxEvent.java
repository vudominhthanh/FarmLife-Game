package world_service.entity;

import jakarta.persistence.*;
import jakarta.validation.constraints.*;
import lombok.*;
import java.time.OffsetDateTime;
import java.util.UUID;
import org.hibernate.annotations.JdbcTypeCode;
import org.hibernate.type.SqlTypes;
import org.springframework.data.domain.Persistable;
import world_service.entity.enums.OutboxStatus;

@Entity
@Table(
        name="outbox_events",
        schema="world",
        indexes=@Index(name="idx_outbox_pending", columnList="created_at")
)
@Getter
@Setter
@Builder
@NoArgsConstructor
@AllArgsConstructor
public class OutboxEvent implements Persistable<UUID> {
    @Id
    @Column(name="event_id", nullable=false, updatable=false)
    private UUID eventId;

    @Column(name="aggregate_type", nullable=false, length=50)
    @NotBlank
    @Size(max=50)
    private String aggregateType;

    @Column(name="aggregate_id", nullable=false, length=100)
    @NotBlank
    @Size(max=100)
    private String aggregateId;

    @Column(name="event_type", nullable=false, length=80)
    @NotBlank
    @Size(max=80)
    private String eventType;

    @JdbcTypeCode(SqlTypes.JSON)
    @Column(nullable=false, columnDefinition="jsonb")
    @NotNull
    private java.util.Map<String,Object> payload;

    @Enumerated(EnumType.STRING)
    @Builder.Default
    @Column(nullable=false, length=20)
    @NotNull
    private OutboxStatus status = OutboxStatus.PENDING;

    @Column(name="retry_count", nullable=false)
    @Builder.Default
    @NotNull
    @Min(0)
    @Max(32767)
    private Short retryCount=0;

    @Column(name="created_at", nullable=false, updatable=false)
    private OffsetDateTime createdAt;

    @Column(name="published_at")
    private OffsetDateTime publishedAt;

    @Transient
    @Builder.Default
    private boolean newEntity = true;

    @Override
    public UUID getId() {
        return eventId;
    }

    @Override
    public boolean isNew() {
        return newEntity || eventId == null || createdAt == null;
    }

    @PostPersist
    @PostLoad
    void markPersisted() {
        this.newEntity = false;
    }

    @PrePersist
    void init() {
        if (eventId == null) eventId = UUID.randomUUID();
        if (createdAt == null) createdAt = OffsetDateTime.now();
    }
}