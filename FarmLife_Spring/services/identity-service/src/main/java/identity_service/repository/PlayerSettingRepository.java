package identity_service.repository;

import identity_service.entity.*;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.UUID;

public interface PlayerSettingRepository extends JpaRepository<PlayerSetting, UUID> {}