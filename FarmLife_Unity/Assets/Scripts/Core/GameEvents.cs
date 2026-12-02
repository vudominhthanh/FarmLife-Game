using System;
using UnityEngine;

namespace FarmLife.Core
{
    public static class GameEvents
    {
        // Session & Backend Sync
        public static event Action OnSessionReady;
        public static event Action OnInventorySynced;
        public static event Action OnFarmSynced;
        public static event Action OnMailboxUpdated;
        public static event Action OnMarketUpdated;
        public static event Action OnSocialUpdated;
        public static event Action<string> OnPlotSyncConfirmed; // plotId

        // Thời gian & Mùa & Thời tiết
        public static event Action<int, int, int, Season, int, WeatherType> OnTimeAdvanced; // minute, hour, day, season, year, weather
        public static event Action<int, Season, int> OnDayChanged; // day, season, year
        public static event Action<Season> OnSeasonChanged;
        public static event Action<WeatherType> OnWeatherChanged;

        // Người chơi & Năng lượng & Cấp độ
        public static event Action<float, float> OnEnergyChanged;
        public static event Action<float> OnEnergyConsumed;
        public static event Action OnEnergyLowWarning;
        public static event Action<long> OnEmergencyExhaustion;
        public static event Action<int> OnPlayerSlept;
        public static event Action<int, long, long> OnPlayerLevelProgressChanged;
        public static event Action<int> OnPlayerLevelUp;

        // Kinh tế (Tiền tệ)
        public static event Action<long, long> OnCoinsChanged; // totalCoins, delta
        public static event Action<long> OnGemsChanged;

        // Trồng trọt & Ô đất
        public static event Action<string, string, bool> OnCropPlanted;
        public static event Action<string> OnPlotWatered;
        public static event Action<string, string, int, bool> OnCropHarvested;
        public static event Action<string, string> OnCropWithered;
        public static event Action<string> OnPlotCleared;

        // Vật phẩm & Kho đồ
        public static event Action<string, int> OnItemPickedUp;
        public static event Action<string, int> OnItemDropped;
        public static event Action<int> OnHotbarSlotSelected;
        public static event Action<string> OnContainerChanged;
        public static event Action<string> OnOpenContainerRequested; // containerId
        public static event Action<string, int> OnSlotInspected; // containerId, slotIndex

        // Chế biến (Cối xay gió)
        public static event Action<string, string> OnMachineJobStarted;
        public static event Action<string, string, int> OnMachineJobCompleted;

        // Mở khóa khu vực & ô đất
        public static event Action<string, int> OnAreaUnlocked;
        public static event Action<string, int> OnPlotUnlocked;

        // Nhiệm vụ
        public static event Action<string, int, int> OnQuestProgressUpdated;
        public static event Action<string> OnQuestCompleted;
        public static event Action OnQuestsRefreshed;

        // UI & Thông báo
        public static event Action<string, string> OnNotificationPosted;
        public static event Action<string, bool> OnWindowToggled;

        // Trigger helpers
        public static void TriggerSessionReady() => OnSessionReady?.Invoke();
        public static void TriggerInventorySynced() => OnInventorySynced?.Invoke();
        public static void TriggerFarmSynced() => OnFarmSynced?.Invoke();
        public static void TriggerMailboxUpdated() => OnMailboxUpdated?.Invoke();
        public static void TriggerMarketUpdated() => OnMarketUpdated?.Invoke();
        public static void TriggerSocialUpdated() => OnSocialUpdated?.Invoke();
        public static void TriggerPlotSyncConfirmed(string plotId) => OnPlotSyncConfirmed?.Invoke(plotId);

        public static void TriggerTimeAdvanced(int m, int h, int d, Season s, int y, WeatherType w) => OnTimeAdvanced?.Invoke(m, h, d, s, y, w);
        public static void TriggerDayChanged(int d, Season s, int y) => OnDayChanged?.Invoke(d, s, y);
        public static void TriggerSeasonChanged(Season s) => OnSeasonChanged?.Invoke(s);
        public static void TriggerWeatherChanged(WeatherType w) => OnWeatherChanged?.Invoke(w);

        public static void TriggerEnergyChanged(float current, float max) => OnEnergyChanged?.Invoke(current, max);
        public static void TriggerEnergyConsumed(float amount) => OnEnergyConsumed?.Invoke(amount);
        public static void TriggerEnergyLowWarning() => OnEnergyLowWarning?.Invoke();
        public static void TriggerEmergencyExhaustion(long fee) => OnEmergencyExhaustion?.Invoke(fee);
        public static void TriggerPlayerSlept(int hours) => OnPlayerSlept?.Invoke(hours);
        public static void TriggerPlayerLevelProgress(int level, long xp, long req) => OnPlayerLevelProgressChanged?.Invoke(level, xp, req);
        public static void TriggerPlayerLevelUp(int newLevel) => OnPlayerLevelUp?.Invoke(newLevel);

        public static void TriggerCoinsChanged(long total, long delta) => OnCoinsChanged?.Invoke(total, delta);
        public static void TriggerGemsChanged(long gems) => OnGemsChanged?.Invoke(gems);

        public static void TriggerCropPlanted(string plotId, string cropCode, bool isGreenhouse) => OnCropPlanted?.Invoke(plotId, cropCode, isGreenhouse);
        public static void TriggerPlotWatered(string plotId) => OnPlotWatered?.Invoke(plotId);
        public static void TriggerCropHarvested(string plotId, string cropCode, int amount, bool isGreenhouse) => OnCropHarvested?.Invoke(plotId, cropCode, amount, isGreenhouse);
        public static void TriggerCropWithered(string plotId, string cropCode) => OnCropWithered?.Invoke(plotId, cropCode);
        public static void TriggerPlotCleared(string plotId) => OnPlotCleared?.Invoke(plotId);

        public static void TriggerItemPickedUp(string itemCode, int amount) => OnItemPickedUp?.Invoke(itemCode, amount);
        public static void TriggerItemDropped(string itemCode, int amount) => OnItemDropped?.Invoke(itemCode, amount);
        public static void TriggerHotbarSlotSelected(int index) => OnHotbarSlotSelected?.Invoke(index);
        public static void TriggerContainerChanged(string containerId) => OnContainerChanged?.Invoke(containerId);
        public static void TriggerOpenContainerRequested(string containerId) => OnOpenContainerRequested?.Invoke(containerId);
        public static void TriggerSlotInspected(string containerId, int slotIndex) => OnSlotInspected?.Invoke(containerId, slotIndex);

        public static void TriggerMachineJobStarted(string machineId, string recipe) => OnMachineJobStarted?.Invoke(machineId, recipe);
        public static void TriggerMachineJobCompleted(string machineId, string outCode, int amount) => OnMachineJobCompleted?.Invoke(machineId, outCode, amount);

        public static void TriggerAreaUnlocked(string areaId, int cost) => OnAreaUnlocked?.Invoke(areaId, cost);
        public static void TriggerPlotUnlocked(string plotId, int cost) => OnPlotUnlocked?.Invoke(plotId, cost);

        public static void TriggerQuestProgressUpdated(string qId, int cur, int target) => OnQuestProgressUpdated?.Invoke(qId, cur, target);
        public static void TriggerQuestCompleted(string qId) => OnQuestCompleted?.Invoke(qId);
        public static void TriggerQuestsRefreshed() => OnQuestsRefreshed?.Invoke();

        public static void TriggerNotification(string title, string msg) => OnNotificationPosted?.Invoke(title, msg);
        public static void TriggerWindowToggled(string windowId, bool isOpen) => OnWindowToggled?.Invoke(windowId, isOpen);
    }
}
