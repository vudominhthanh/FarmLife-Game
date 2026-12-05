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

    @Scheduled(fixedDelayString = "${farmlife.ai.schedule-interval-ms:300000}")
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
            Map<String, Object> schedule = npc.getScheduleJson();
            if (schedule == null || schedule.isEmpty()) continue;

            FsmState desired = resolveDesiredState(schedule, nowHhMm);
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
}
