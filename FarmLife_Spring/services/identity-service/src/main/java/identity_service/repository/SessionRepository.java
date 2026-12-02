package identity_service.repository;

import identity_service.entity.*;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface SessionRepository extends JpaRepository<Session, UUID> {
    Optional<Session> findByRefreshTokenHash(String refreshTokenHash);
    Optional<Session> findByAccessTokenHash(String accessTokenHash);
    List<Session> findAllByPlayer_PlayerIdAndRevokedAtIsNull(UUID playerId);
}
