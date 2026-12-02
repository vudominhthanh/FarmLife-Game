using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Progression
{
    public class AreaBoundaryView : MonoBehaviour, IInteractable
    {
        [Header("Area Reference")]
        [SerializeField] private AreaDefinition areaDefinition;
        [SerializeField] private GameObject visualObstacle;
        [SerializeField] private GameObject lockedSign;

        private AreaUnlockService unlockService;
        private Wallet wallet;
        private PlayerProfile profile;

        public string InteractionPrompt => areaDefinition == null
            ? "Khu vực khóa"
            : $"Nhấn [E] để mở khóa {areaDefinition.AreaName} (Lv.{areaDefinition.RequiredLevel}, {areaDefinition.UnlockCostCoins} Coins)";

        public void BindServices(AreaUnlockService service, Wallet w, PlayerProfile p)
        {
            unlockService = service;
            wallet = w;
            profile = p;
            UpdateVisuals();
        }

        private void OnEnable() => GameEvents.OnAreaUnlocked += HandleAreaUnlocked;
        private void OnDisable() => GameEvents.OnAreaUnlocked -= HandleAreaUnlocked;

        private void HandleAreaUnlocked(string id, int cost)
        {
            if (areaDefinition != null && areaDefinition.AreaId == id) UpdateVisuals();
        }

        public void UpdateVisuals()
        {
            if (areaDefinition == null || unlockService == null) return;
            bool isUnlocked = unlockService.IsAreaUnlocked(areaDefinition.AreaId);
            if (visualObstacle != null) visualObstacle.SetActive(!isUnlocked);
            if (lockedSign != null) lockedSign.SetActive(!isUnlocked);
        }

        public void Interact(GameObject player)
        {
            if (areaDefinition == null || unlockService == null) return;
            if (unlockService.IsAreaUnlocked(areaDefinition.AreaId))
            {
                GameEvents.TriggerNotification("Khu vực đã mở", $"{areaDefinition.AreaName} đã sẵn sàng canh tác!");
                return;
            }

            if (unlockService.UnlockArea(areaDefinition.AreaId, wallet, profile.Progression, out string error))
            {
                UpdateVisuals();
            }
            else
            {
                GameEvents.TriggerNotification("Chưa thể mở khóa", error);
            }
        }
    }
}
