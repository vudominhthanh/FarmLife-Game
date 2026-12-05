package ai_service.dto;

public record GeneratedQuestDto(
        String title,
        String dialogueText,
        String targetItemCode,
        String goalType,
        int goalTarget,
        long coinReward,
        long xpReward
) {}
