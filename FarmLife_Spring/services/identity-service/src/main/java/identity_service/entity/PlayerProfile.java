package identity_service.entity;

import jakarta.persistence.*;
import jakarta.validation.constraints.*;
import lombok.*;
import org.springframework.data.domain.Persistable;

import java.time.Instant;
import java.util.UUID;

@Entity
@Table(name = "player_profiles", schema = "identity")
@Getter
@Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor
public class PlayerProfile implements Persistable<UUID> {

    @Id
    @Column(name = "player_id", nullable = false, updatable = false)
    private UUID playerId;

    @MapsId
    @OneToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "player_id", nullable = false)
    private Player player;

    @NotNull
    @Builder.Default
    @Min(1)
    @Column(name = "level", nullable = false)
    private Integer level = 1;

    @NotNull
    @Builder.Default
    @Min(0)
    @Column(name = "xp", nullable = false)
    private Long xp = 0L;

    @Size(max = 50)
    @Column(name = "title_code", length = 50)
    private String titleCode;

    @Size(max = 2000)
    @Column(name = "bio", columnDefinition = "TEXT")
    private String bio;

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
