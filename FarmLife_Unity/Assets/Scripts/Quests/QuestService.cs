using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Quests
{
    /// <summary>
    /// Connects to Social-Quest Service (/api/v1/quests) and AI Quest Generator (/api/v1/ai/npc/ready-quests).
    /// </summary>
    public class QuestService : MonoBehaviour
    {
        public List<QuestViewItem> ActiveQuests { get; private set; } = new();

        public async Task RefreshQuestsAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null)
            {
                SeedOfflineDefaultsIfEmpty();
                GameEvents.TriggerQuestsRefreshed();
                return;
            }

            var catalogTask = ApiClient.Instance.GetAsync<List<QuestResponse>>(ApiEndpoints.QuestsCatalog);
            var myTask = ApiClient.Instance.GetAsync<List<PlayerQuestResponse>>(ApiEndpoints.QuestsMe);
            var pregenTask = ApiClient.Instance.GetAsync<List<PregeneratedQuestResponse>>(ApiEndpoints.AiNpcReadyQuests);

            await Task.WhenAll(catalogTask, myTask, pregenTask);

            var catalogMap = new Dictionary<string, QuestResponse>();
            if (catalogTask.Result.IsSuccess && catalogTask.Result.Data != null)
            {
                foreach (var q in catalogTask.Result.Data) catalogMap[q.QuestCode] = q;
            }

            ActiveQuests.Clear();

            if (myTask.Result.IsSuccess && myTask.Result.Data != null)
            {
                foreach (var pq in myTask.Result.Data)
                {
                    catalogMap.TryGetValue(pq.QuestCode, out var def);
                    bool completed = string.Equals(pq.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase)
                                     || string.Equals(pq.Status, "CLAIMED", StringComparison.OrdinalIgnoreCase);
                    bool claimed = string.Equals(pq.Status, "CLAIMED", StringComparison.OrdinalIgnoreCase);

                    long coins = 0;
                    long xp = 0;
                    if (def?.RewardJson != null)
                    {
                        if (def.RewardJson.TryGetValue("coins", out var cVal) && cVal != null) long.TryParse(cVal.ToString(), out coins);
                        if (def.RewardJson.TryGetValue("xp", out var xVal) && xVal != null) long.TryParse(xVal.ToString(), out xp);
                    }

                    ActiveQuests.Add(new QuestViewItem
                    {
                        PlayerQuestId = pq.PlayerQuestId,
                        QuestCode = pq.QuestCode,
                        Title = def != null ? def.Title : pq.QuestCode,
                        Description = def != null ? def.Description : string.Empty,
                        CurrentProgress = pq.Progress,
                        TargetAmount = def != null ? def.GoalTarget : 1,
                        IsCompleted = completed,
                        IsClaimed = claimed,
                        IsAiGenerated = def != null && def.IsPersonalized,
                        SourceNpcCode = def?.SourceNpcCode,
                        RewardCoins = coins,
                        RewardXp = xp
                    });
                }
            }

            if (pregenTask.Result.IsSuccess && pregenTask.Result.Data != null)
            {
                foreach (var aiQ in pregenTask.Result.Data)
                {
                    string title = aiQ.QuestPayload != null && aiQ.QuestPayload.TryGetValue("title", out var t)
                        ? t?.ToString() : $"Nhiệm vụ từ {aiQ.NpcCode}";
                    ActiveQuests.Add(new QuestViewItem
                    {
                        PlayerQuestId = aiQ.PregenId,
                        QuestCode = $"ai_{aiQ.NpcCode}",
                        Title = title,
                        Description = aiQ.DialogueText,
                        CurrentProgress = 0,
                        TargetAmount = 1,
                        IsAiGenerated = true,
                        SourceNpcCode = aiQ.NpcCode
                    });
                }
            }

            GameEvents.TriggerQuestsRefreshed();
        }

        public async Task<bool> ClaimRewardAsync(string playerQuestId)
        {
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null)
            {
                var res = await ApiClient.Instance.PostAsync<object, ClaimQuestRewardResponse>(
                    ApiEndpoints.QuestClaim(playerQuestId), null);
                if (res.IsSuccess && res.Data != null && res.Data.Success)
                {
                    GameEvents.TriggerNotification("Nhận thưởng nhiệm vụ", res.Data.Message ?? "Đã nhận phần thưởng!");
                    await RefreshQuestsAsync();
                    return true;
                }
                GameEvents.TriggerNotification("Chưa thể nhận", res.Data?.Message ?? res.FriendlyErrorMessage);
                return false;
            }

            var item = ActiveQuests.Find(q => q.PlayerQuestId == playerQuestId);
            if (item != null && item.IsCompleted && !item.IsClaimed)
            {
                item.IsClaimed = true;
                GameEvents.TriggerQuestsRefreshed();
                return true;
            }
            return false;
        }

        public async Task<PregeneratedQuestResponse> GenerateAiQuestFromNpcAsync(string npcCode, string context = "player visited")
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return null;

            var res = await ApiClient.Instance.PostAsync<GenerateQuestRequest, PregeneratedQuestResponse>(
                ApiEndpoints.AiNpcGenerateQuest(npcCode),
                new GenerateQuestRequest { NpcCode = npcCode, Context = context });

            if (res.IsSuccess && res.Data != null)
            {
                await RefreshQuestsAsync();
                return res.Data;
            }
            return null;
        }

        private void SeedOfflineDefaultsIfEmpty()
        {
            if (ActiveQuests.Count > 0) return;
            ActiveQuests.Add(new QuestViewItem
            {
                PlayerQuestId = "offline_q1",
                QuestCode = "daily_harvest_wheat",
                Title = "Thu hoạch Lúa Mì",
                Description = "Thu hoạch 5 bó Lúa Mì ngoài vườn",
                CurrentProgress = 0,
                TargetAmount = 5,
                RewardCoins = 150,
                RewardXp = 40
            });
        }
    }
}
