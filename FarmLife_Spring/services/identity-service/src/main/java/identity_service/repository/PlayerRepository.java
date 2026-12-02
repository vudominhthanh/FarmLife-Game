package identity_service.repository;

import identity_service.entity.Player;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.Optional;
import java.util.UUID;

public interface PlayerRepository extends JpaRepository<Player, UUID> {
    @Query("SELECT p FROM Player p WHERE p.account.accountId = :accountId")
    Optional<Player> findByAccountId(@Param("accountId") UUID accountId);
}
