package identity_service.entity;

import identity_service.entity.enums.PlayerStyleTag;
import jakarta.persistence.*;
import jakarta.validation.constraints.*;
import org.hibernate.annotations.JdbcTypeCode;
import org.hibernate.type.SqlTypes;
import org.springframework.data.domain.Persistable;
import lombok.*;

import java.time.Instant;
import java.util.HashMap;
import java.util.Map;
import java.util.UUID;

@Entity
@Table(
        name = "playstyles",
        schema = "identity",
        indexes = {
                @Index(name = "idx_playstyles_ai", columnList = "ai_profiled_at")
        }
)
@Getter
@Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor
public class Playstyle implements Persistable<UUID> {

    @Id
    @Column(name = "player_id", nullable = false)
    private UUID playerId;

    @MapsId
    @OneToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "player_id", nullable = false)
    private PlayerProfile profile;

    @Builder.Default
    @JdbcTypeCode(SqlTypes.ARRAY)
    @Column(
            name = "preferred_crop_codes",
            columnDefinition = "text[]"
    )
    private String[] preferredCropCodes = new String[0];

    @Builder.Default
    @JdbcTypeCode(SqlTypes.ARRAY)
    @Column(
            name = "preferred_animal_codes",
            columnDefinition = "text[]"
    )
    private String[] preferredAnimalCodes = new String[0];

    @Enumerated(EnumType.STRING)
    @Column(name = "play_style_tag", length = 30)
    private PlayerStyleTag playStyleTag;

    @NotNull
    @Builder.Default
    @JdbcTypeCode(SqlTypes.JSON)
    @Column(name = "tags", nullable = false, columnDefinition = "jsonb")
    private Map<String, Object> tags = new HashMap<>();

    @Column(name = "ai_profiled_at")
    private Instant aiProfiledAt;

    @Version
    @NotNull
    @Builder.Default
    @Min(0)
    @Column(name = "version", nullable = false)
    private Long version = 0L;

    @NotNull
    @Column(name = "updated_at", nullable = false)
    private Instant updatedAt;

    @Transient
    @Builder.Default
    private boolean newEntity = true;

    @Override
    public UUID getId() {
        return playerId;
    }

    @Override
    public boolean isNew() {
        return newEntity || playerId == null;
    }

    @PostPersist
    @PostLoad
    void markPersisted() {
        this.newEntity = false;
    }

    @PrePersist
    @PreUpdate
    protected void onUpdate() {
        updatedAt = Instant.now();
    }
}
