package identity_service.entity;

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
@Table(name = "player_settings", schema = "identity")
@Getter
@Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor
public class PlayerSetting implements Persistable<UUID> {

    @Id
    @Column(name = "player_id", nullable = false)
    private UUID playerId;

    @MapsId
    @OneToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "player_id", nullable = false)
    private PlayerProfile profile;

    @NotBlank
    @Builder.Default
    @Size(max = 10)
    @Pattern(regexp = "^[a-zA-Z-]+$")
    @Column(name = "language", nullable = false, length = 10)
    private String language = "vi";

    @NotNull
    @Builder.Default
    @Min(0)
    @Max(100)
    @Column(name = "music_volume", nullable = false)
    private Short musicVolume = 80;

    @NotNull
    @Builder.Default
    @Min(0)
    @Max(100)
    @Column(name = "sfx_volume", nullable = false)
    private Short sfxVolume = 100;

    @NotNull
    @Builder.Default
    @JdbcTypeCode(SqlTypes.JSON)
    @Column(name = "notifications", nullable = false, columnDefinition = "jsonb")
    private Map<String, Object> notifications = new HashMap<>(Map.of("quest", true, "social", true, "market", true));

    @NotNull
    @Builder.Default
    @JdbcTypeCode(SqlTypes.JSON)
    @Column(name = "privacy", nullable = false, columnDefinition = "jsonb")
    private Map<String, Object> privacy = new HashMap<>(Map.of("show_online", true, "allow_gift", true));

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
