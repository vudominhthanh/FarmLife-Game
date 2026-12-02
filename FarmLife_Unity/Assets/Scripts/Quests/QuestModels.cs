using System;
using UnityEngine;

namespace FarmLife.Quests
{
    [Serializable]
    public class QuestViewItem
    {
        public string PlayerQuestId;
        public string QuestCode;
        public string Title;
        public string Description;
        public int CurrentProgress;
        public int TargetAmount;
        public bool IsCompleted;
        public bool IsClaimed;
        public bool IsAiGenerated;
        public string SourceNpcCode;
        public long RewardCoins;
        public long RewardXp;
    }
}
