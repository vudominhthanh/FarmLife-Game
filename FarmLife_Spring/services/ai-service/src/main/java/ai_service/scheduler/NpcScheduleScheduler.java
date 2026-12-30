package ai_service.scheduler;

import ai_service.config.AiProperties;
import ai_service.entity.NpcAgent;
import ai_service.entity.enums.FsmState;
import ai_service.repository.NpcAgentRepository;
import ai_service.service.AiOutboxService;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.time.LocalTime;
import java.time.ZoneId;
import java.time.format.DateTimeFormatter;
import java.util.*;

@Component
@RequiredArgsConstructor
@Slf4j
public class NpcScheduleScheduler {

    private static final DateTimeFormatter HH_MM = DateTimeFormatter.ofPattern("HH:mm");

    private final AiProperties aiProperties;
    private final NpcAgentRepository npcAgentRepository;
    private final AiOutboxService outboxService;

    @Scheduled(fixedDelayString = "${farmlife.ai.schedule-interval-ms:30000}")
    @Transactional
    public void evaluateNpcSchedules() {
        List<NpcAgent> npcs = npcAgentRepository.findByIsActiveTrue();
        if (npcs.isEmpty()) return;

        ZoneId zoneId;
        try {
            zoneId = ZoneId.of(aiProperties.getScheduleZone());
        } catch (Exception ex) {
            zoneId = ZoneId.of("UTC");
        }
        String nowHhMm = LocalTime.now(zoneId).format(HH_MM);

        for (NpcAgent npc : npcs) {
            FsmState desired;
            if ("npc_merchant_lily".equals(npc.getNpcCode())) {
                desired = isMerchantPresentNow() ? FsmState.TRADING : FsmState.IDLE;
            } else {
                Map<String, Object> schedule = npc.getScheduleJson();
                if (schedule == null || schedule.isEmpty()) continue;
                desired = resolveDesiredState(schedule, nowHhMm);
            }
            if (desired == null || desired == npc.getFsmState()) continue;

            FsmState oldState = npc.getFsmState();
            npc.setFsmState(desired);
            npc.setLastStateChangeAt(Instant.now());
            npcAgentRepository.save(npc);

            Map<String, Object> payload = new HashMap<>();
            payload.put("eventId", UUID.randomUUID().toString());
            payload.put("npcCode", npc.getNpcCode());
            payload.put("oldState", oldState.name());
            payload.put("newState", desired.name());
            payload.put("mapCode", npc.getCurrentMapCode());
            payload.put("coordX", npc.getCoordX());
            payload.put("coordY", npc.getCoordY());
            payload.put("changedAt", Instant.now().toString());

            outboxService.enqueue("NPC", npc.getNpcCode(), "npc-state-changed.v1", payload);
            log.debug("NPC {} schedule transition {} -> {} at {}", npc.getNpcCode(), oldState, desired, nowHhMm);
        }
    }

    private FsmState resolveDesiredState(Map<String, Object> schedule, String nowHhMm) {
        TreeMap<String, String> sorted = new TreeMap<>();
        for (Map.Entry<String, Object> entry : schedule.entrySet()) {
            if (entry.getKey() != null && entry.getValue() != null) {
                sorted.put(entry.getKey().trim(), String.valueOf(entry.getValue()).trim());
            }
        }
        if (sorted.isEmpty()) return null;

        Map.Entry<String, String> active = sorted.floorEntry(nowHhMm);
        if (active == null) {
            active = sorted.lastEntry();
        }
        try {
            return FsmState.valueOf(active.getValue().toUpperCase(Locale.ROOT));
        } catch (IllegalArgumentException ex) {
            return null;
        }
    }

    private boolean isMerchantPresentNow() {
        long nowSec = Instant.now().getEpochSecond();
        long bucket = Math.floorDiv(nowSec, 1800L);
        long slotStart = bucket * 1800L;
        boolean spawns = (splitMix64(bucket ^ 0x517CC1B727220A95L) & 1L) == 0L;
        long staySeconds = 300L + Long.remainderUnsigned(
                splitMix64(bucket ^ 0x9E3779B97F4A7C15L), 301L);
        boolean present = spawns && nowSec >= slotStart && nowSec < slotStart + staySeconds;
        boolean isMerchant = (splitMix64(bucket ^ 0xD6E8FEB86659FD93L) & 1L) == 0L;
        return present && isMerchant;
    }

    private static long splitMix64(long z) {
        z += 0x9E3779B97F4A7C15L;
        z = (z ^ (z >>> 30)) * 0xBF58476D1CE4E5B9L;
        z = (z ^ (z >>> 30)) * 0x94D049BB133111EBL;
        return z ^ (z >>> 31);
    }

}
