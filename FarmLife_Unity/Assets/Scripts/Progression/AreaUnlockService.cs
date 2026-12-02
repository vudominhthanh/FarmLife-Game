using System.Collections.Generic;
using FarmLife.Core;

namespace FarmLife.Progression
{
    public class AreaUnlockService
    {
        private readonly Dictionary<string, AreaDefinition> areaCatalog = new();
        private readonly HashSet<string> unlockedAreaIds = new();

        public IReadOnlyDictionary<string, AreaDefinition> Catalog => areaCatalog;
        public IReadOnlyCollection<string> UnlockedAreaIds => unlockedAreaIds;

        public void RegisterArea(AreaDefinition area)
        {
            if (area == null) return;
            areaCatalog[area.AreaId] = area;
            if (area.IsUnlockedByDefault) unlockedAreaIds.Add(area.AreaId);
        }

        public bool IsAreaUnlocked(string areaId) => string.IsNullOrEmpty(areaId) || unlockedAreaIds.Contains(areaId);

        public bool UnlockArea(string areaId, Wallet wallet, PlayerProgression progression, out string error)
        {
            error = string.Empty;
            if (!areaCatalog.TryGetValue(areaId, out var area))
            {
                error = "Khu vực không tồn tại!";
                return false;
            }
            if (unlockedAreaIds.Contains(areaId))
            {
                error = "Khu vực này đã được mở khóa!";
                return false;
            }
            if (progression.Level < area.RequiredLevel)
            {
                error = $"Yêu cầu Cấp độ {area.RequiredLevel} để mở khóa khu vực này!";
                return false;
            }
            if (!wallet.CanAfford(area.UnlockCostCoins))
            {
                error = $"Không đủ tiền! Cần {area.UnlockCostCoins} Coins (hiện có: {wallet.TotalCoins}).";
                return false;
            }

            wallet.DeductCoins(area.UnlockCostCoins);
            unlockedAreaIds.Add(areaId);
            GameEvents.TriggerAreaUnlocked(areaId, (int)area.UnlockCostCoins);
            GameEvents.TriggerNotification("MỞ KHÓA KHU VỰC MỚI!", $"Chúc mừng bạn đã mở khóa {area.AreaName}!");
            return true;
        }

        public void LoadUnlockedAreas(IEnumerable<string> loadedIds)
        {
            if (loadedIds == null) return;
            foreach (var id in loadedIds) unlockedAreaIds.Add(id);
        }
    }
}
