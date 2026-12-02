using System;
using FarmLife.Core;
using FarmLife.Progression;
using UnityEngine;

namespace FarmLife.Quests
{
    public class QuestController : MonoBehaviour
    {
        private QuestService service;
        private PlayerLevelController levelController;

        public QuestService Service => service;

        private void Awake()
        {
            service = GetComponent<QuestService>() ?? gameObject.AddComponent<QuestService>();
        }

        public void Bind(PlayerLevelController lvlCtrl) => levelController = lvlCtrl;

        private void OnEnable()
        {
            GameEvents.OnCropHarvested += HandleCropHarvested;
            GameEvents.OnPlotWatered += HandlePlotWatered;
            GameEvents.OnMarketUpdated += HandleMarketUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnCropHarvested -= HandleCropHarvested;
            GameEvents.OnPlotWatered -= HandlePlotWatered;
            GameEvents.OnMarketUpdated -= HandleMarketUpdated;
        }

        private void HandleCropHarvested(string plotId, string cropCode, int amount, bool isGh)
        {
            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode)
            {
                _ = service?.RefreshQuestsAsync();
                return;
            }
            AdvanceLocalQuest("harvest", amount);
        }

        private void HandlePlotWatered(string plotId)
        {
            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode) return;
            AdvanceLocalQuest("water", 1);
        }

        private void HandleMarketUpdated()
        {
            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode)
            {
                _ = service?.RefreshQuestsAsync();
            }
        }

        private void AdvanceLocalQuest(string keyword, int delta)
        {
            if (service == null) return;
            foreach (var q in service.ActiveQuests)
            {
                if (q.IsCompleted || q.IsClaimed) continue;
                if (q.QuestCode != null && q.QuestCode.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    q.CurrentProgress = Mathf.Min(q.TargetAmount, q.CurrentProgress + delta);
                    if (q.CurrentProgress >= q.TargetAmount)
                    {
                        q.IsCompleted = true;
                        GameEvents.TriggerQuestCompleted(q.QuestCode);
                        GameEvents.TriggerNotification("Hoàn thành nhiệm vụ!", $"'{q.Title}' đã xong — nhấn nhận thưởng!");
                    }
                    GameEvents.TriggerQuestsRefreshed();
                }
            }
        }

        public async void ClaimQuest(QuestViewItem item)
        {
            if (item == null || service == null) return;
            bool ok = await service.ClaimRewardAsync(item.PlayerQuestId);
            if (!ok || levelController == null) return;

            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode)
            {
                await System.Threading.Tasks.Task.Delay(600);
                await levelController.LoadFromBackendAsync();
                if (GameManager.Instance != null && GameManager.Instance.InventoryCtrl != null && GameManager.Instance.InventoryCtrl.Service != null)
                {
                    await GameManager.Instance.InventoryCtrl.Service.FetchInventoryAsync();
                }
            }
            else
            {
                if (item.RewardCoins > 0) levelController.Wallet.AddCoins(item.RewardCoins);
                if (item.RewardXp > 0) levelController.AddXp(item.RewardXp);
            }
        }
    }
}
