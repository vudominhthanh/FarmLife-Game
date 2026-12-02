package commonlib.idempotency;

import jakarta.persistence.*;
import lombok.*;
import org.hibernate.annotations.JdbcTypeCode;
import org.hibernate.type.SqlTypes;

import java.time.Instant;
import java.util.UUID;

@Entity
@Table(
        name = "idempotency_keys",
        indexes = {
                @Index(name = "idx_idem_expires", columnList = "expires_at")
        }
)
@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class IdempotencyKeyEntity {

    @Id
    @Column(name = "key", nullable = false, updatable = false)
    private UUID key;

    @Column(name = "player_id", nullable = false)
    private UUID playerId;

    @Column(name = "endpoint", nullable = false, length = 120)
    private String endpoint;

    @Column(name = "request_hash", nullable = false, columnDefinition = "text")
    private String requestHash;

    @Column(name = "response_status")
    private Short responseStatus;

    @JdbcTypeCode(SqlTypes.JSON)
    @Column(name = "response_body", columnDefinition = "jsonb")
    private String responseBody;

    @Column(name = "created_at", nullable = false, updatable = false)
    private Instant createdAt;

    @Column(name = "expires_at", nullable = false)
    private Instant expiresAt;

    public boolean isInProgress() {
        return this.responseStatus == null;
    }

    public boolean isCompleted() {
        return this.responseStatus != null;
    }
}
