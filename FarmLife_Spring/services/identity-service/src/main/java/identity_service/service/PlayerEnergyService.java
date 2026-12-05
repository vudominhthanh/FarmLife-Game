package identity_service.service;

import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import identity_service.dto.PlayerEnergyResponse;
import identity_service.entity.PlayerProfile;
import identity_service.entity.PlayerStat;
import identity_service.entity.Playstyle;
import identity_service.entity.enums.PlayerStyleTag;
import identity_service.repository.PlayerProfileRepository;
import identity_service.repository.PlayerStatRepository;
import identity_service.repository.PlaystyleRepository;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Duration;
import java.time.Instant;
import java.util.HashMap;
import java.util.Map;
import java.util.UUID;

@Service
@RequiredArgsConstructor
@Slf4j
public class PlayerEnergyService {

    public static final double MAX_ENERGY = 100.0;
    public static final double LOW_ENERGY_SLEEP_THRESHOLD = 30.0;
    public static final long AUTO_RECOVER_INACTIVITY_SECONDS = 900L; // 15 minutes real-time offline

    private static final String KEY_ENERGY = "currentEnergy";

    private final PlaystyleRepository playstyleRepository;
    private final PlayerStatRepository playerStatRepository;
    private final PlayerProfileRepository profileRepository;

    @Transactional
    public PlayerEnergyResponse getEnergy(UUID playerId) {
        Playstyle ps = ensurePlaystyle(playerId);
        PlayerStat stat = ensureStats(playerId);
        Instant now = Instant.now();

        double cur = extractEnergy(ps.getTags());
        boolean recovered = false;

        if (stat.getLastActiveAt() != null) {
            long inactiveSeconds = Duration.between(stat.getLastActiveAt(), now).getSeconds();
            if (inactiveSeconds >= AUTO_RECOVER_INACTIVITY_SECONDS && cur < MAX_ENERGY) {
                cur = MAX_ENERGY;
                recovered = true;
                updateTagsEnergy(ps, cur);
                log.info("Auto-reset full energy for player {} after {}s inactivity", playerId, inactiveSeconds);
            }
        }

        stat.setLastActiveAt(now);
        stat.setUpdatedAt(now);
        playerStatRepository.save(stat);

        return new PlayerEnergyResponse(cur, MAX_ENERGY, cur <= LOW_ENERGY_SLEEP_THRESHOLD, recovered, stat.getLastActiveAt());
    }

    @Transactional
    public PlayerEnergyResponse consumeEnergy(UUID playerId, double amount) {
        Playstyle ps = ensurePlaystyle(playerId);
        PlayerStat stat = ensureStats(playerId);
        Instant now = Instant.now();

        double cur = extractEnergy(ps.getTags());
        double delta = Math.max(0.0, amount);
        cur = Math.max(0.0, Math.min(MAX_ENERGY, cur - delta));

        updateTagsEnergy(ps, cur);
        stat.setLastActiveAt(now);
        stat.setUpdatedAt(now);
        playerStatRepository.save(stat);

        return new PlayerEnergyResponse(cur, MAX_ENERGY, cur <= LOW_ENERGY_SLEEP_THRESHOLD, false, stat.getLastActiveAt());
    }

    @Transactional
    public PlayerEnergyResponse sleep(UUID playerId) {
        Playstyle ps = ensurePlaystyle(playerId);
        PlayerStat stat = ensureStats(playerId);
        Instant now = Instant.now();

        double cur = extractEnergy(ps.getTags());
        if (cur > LOW_ENERGY_SLEEP_THRESHOLD) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST,
                    "Chỉ có thể đi ngủ khi năng lượng thấp (<= " + (int) LOW_ENERGY_SLEEP_THRESHOLD + "%). Hiện tại: " + (int) Math.ceil(cur));
        }

        cur = MAX_ENERGY;
        updateTagsEnergy(ps, cur);
        stat.setLastActiveAt(now);
        stat.setUpdatedAt(now);
        playerStatRepository.save(stat);

        log.info("Player {} slept (+8h game time) and restored full energy", playerId);
        return new PlayerEnergyResponse(cur, MAX_ENERGY, false, false, stat.getLastActiveAt());
    }

    private Playstyle ensurePlaystyle(UUID playerId) {
        return playstyleRepository.findById(playerId).orElseGet(() -> {
            PlayerProfile profile = requireProfile(playerId);
            Map<String, Object> tags = new HashMap<>();
            tags.put(KEY_ENERGY, MAX_ENERGY);
            return playstyleRepository.save(Playstyle.builder()
                    .profile(profile)
                    .playStyleTag(PlayerStyleTag.CASUAL)
                    .tags(tags)
                    .updatedAt(Instant.now())
                    .build());
        });
    }

    private PlayerStat ensureStats(UUID playerId) {
        return playerStatRepository.findById(playerId).orElseGet(() -> {
            PlayerProfile profile = requireProfile(playerId);
            return playerStatRepository.save(PlayerStat.builder()
                    .profile(profile)
                    .lastActiveAt(Instant.now())
                    .updatedAt(Instant.now())
                    .build());
        });
    }

    private PlayerProfile requireProfile(UUID playerId) {
        return profileRepository.findById(playerId).orElseThrow(() ->
                new BusinessException(CommonErrorCode.PLAYER_NOT_FOUND, "Player profile not found: " + playerId));
    }

    private double extractEnergy(Map<String, Object> tags) {
        if (tags == null || !tags.containsKey(KEY_ENERGY) || tags.get(KEY_ENERGY) == null) {
            return MAX_ENERGY;
        }
        try {
            double val = Double.parseDouble(String.valueOf(tags.get(KEY_ENERGY)));
            return Math.max(0.0, Math.min(MAX_ENERGY, val));
        } catch (NumberFormatException ignored) {
            return MAX_ENERGY;
        }
    }

    private void updateTagsEnergy(Playstyle ps, double energy) {
        Map<String, Object> next = ps.getTags() != null ? new HashMap<>(ps.getTags()) : new HashMap<>();
        next.put(KEY_ENERGY, energy);
        ps.setTags(next);
        ps.setUpdatedAt(Instant.now());
        playstyleRepository.save(ps);
    }
}
