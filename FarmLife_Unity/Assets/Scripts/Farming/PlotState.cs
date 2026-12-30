using System;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Farming
{
    [Serializable]
    public class CropInstance
    {
        [SerializeField] private string cropCode;
        [SerializeField] private int currentStage;
        [SerializeField] private int growthProgressMinutes;
        [SerializeField] private float soilMoisture;
        [SerializeField] private int daysWithoutWater;
        [SerializeField] private bool isReady;
        [SerializeField] private bool isWithered;
        [SerializeField] private bool isGreenhouse;
        [SerializeField] private long plantedAtGameMinute;
        [SerializeField] private long lastWateredGameMinute;

        public string CropCode => cropCode;
        public int CurrentStage => currentStage;
        public int GrowthProgressMinutes => growthProgressMinutes;
        public float SoilMoisture => soilMoisture;
        public int DaysWithoutWater => daysWithoutWater;
        public bool IsReady => isReady;
        public bool IsWithered => isWithered;
        public bool IsGreenhouse => isGreenhouse;

        public CropInstance() { }

        public CropInstance(string code, bool inGreenhouse, long gameMinute)
        {
            cropCode = code;
            currentStage = 0;
            growthProgressMinutes = 0;
            soilMoisture = 100f;
            daysWithoutWater = 0;
            isReady = false;
            isWithered = false;
            isGreenhouse = inGreenhouse;
            plantedAtGameMinute = gameMinute;
            lastWateredGameMinute = gameMinute;
        }

        private DateTimeOffset? readyAtUtc;
        private DateTimeOffset? plantedAtUtc;

        public void SyncFromServer(ActivePlantingResponse server, int totalStages = 6)
        {
            if (server == null) return;
            cropCode = server.CropCode;
            currentStage = server.CurrentStage;
            soilMoisture = server.Watered ? 100f : 0f;
            isWithered = server.Withered || string.Equals(server.Status, "WITHERED", StringComparison.OrdinalIgnoreCase);

            if (DateTimeOffset.TryParse(server.PlantedAt, out var pDt)) plantedAtUtc = pDt.ToUniversalTime();
            if (DateTimeOffset.TryParse(server.ReadyAt, out var rDt)) readyAtUtc = rDt.ToUniversalTime();

            RefreshOnlineProgress(Mathf.Max(1, totalStages));
            if (string.Equals(server.Status, "READY", StringComparison.OrdinalIgnoreCase)) isReady = true;
        }

        public bool RefreshOnlineProgress(int totalStages)
        {
            if (isWithered) { isReady = false; return false; }
            if (readyAtUtc.HasValue)
            {
                var now = DateTimeOffset.UtcNow;
                if (now >= readyAtUtc.Value)
                {
                    currentStage = Mathf.Max(1, totalStages - 1);
                    isReady = true;
                    return true;
                }
                if (plantedAtUtc.HasValue && readyAtUtc.Value > plantedAtUtc.Value && totalStages > 1)
                {
                    double total = (readyAtUtc.Value - plantedAtUtc.Value).TotalSeconds;
                    double elapsed = Math.Max(0d, (now - plantedAtUtc.Value).TotalSeconds);
                    float ratio = Mathf.Clamp01((float)(elapsed / total));
                    currentStage = Mathf.Clamp(Mathf.FloorToInt(ratio * totalStages), 0, Math.Max(0, totalStages - 1));
                }
            }
            return isReady;
        }

        public void Water(long gameMinute)
        {
            soilMoisture = 100f;
            daysWithoutWater = 0;
            lastWateredGameMinute = gameMinute;
        }

        public void DrainDailyMoisture()
        {
            soilMoisture = Mathf.Max(0f, soilMoisture - 50f);
            if (soilMoisture <= 0f) daysWithoutWater++;
        }

        public void AdvanceGrowth(int minutes, CropData def)
        {
            if (isReady || isWithered || def == null) return;
            if (soilMoisture <= 0f) return;

            growthProgressMinutes += minutes;
            int[] stages = def.StageDurations;
            if (stages != null && currentStage < stages.Length && growthProgressMinutes >= stages[currentStage])
            {
                growthProgressMinutes = 0;
                currentStage++;
                if (currentStage >= stages.Length) isReady = true;
            }
        }

        public void Wither()
        {
            isWithered = true;
            isReady = false;
        }

        public void ResetForRegrowth(int stage)
        {
            currentStage = stage;
            growthProgressMinutes = 0;
            isReady = false;
            isWithered = false;
        }
    }

    [Serializable]
    public class PlotState
    {
        [SerializeField] private string plotId;
        [SerializeField] private string areaId;
        [SerializeField] private short coordX;
        [SerializeField] private short coordY;
        [SerializeField] private SoilState soilState = SoilState.Empty;
        [SerializeField] private CropInstance crop;
        [SerializeField] private bool isUnlocked = true;
        [SerializeField] private bool isGreenhouse = false;
        [SerializeField] private bool isPendingServer = false;

        public string PlotId => plotId;
        public string AreaId => areaId;
        public short CoordX => coordX;
        public short CoordY => coordY;
        public SoilState SoilState => soilState;
        public CropInstance Crop => crop;
        public bool IsUnlocked => isUnlocked;
        public bool IsGreenhouse => isGreenhouse;
        public bool IsPendingServer => isPendingServer;

        public bool IsOccupied => crop != null;
        public bool IsReady => crop != null && crop.IsReady;
        public bool IsWithered => crop != null && crop.IsWithered;

        public PlotState(string id, string area, bool unlocked = true, bool greenhouse = false)
        {
            plotId = id;
            areaId = area;
            isUnlocked = unlocked;
            isGreenhouse = greenhouse;
            soilState = SoilState.Empty;
        }

        public void SyncFromServer(PlotResponse serverPlot, int totalStages = 6)
        {
            if (serverPlot == null) return;
            plotId = serverPlot.PlotId;
            coordX = serverPlot.CoordX;
            coordY = serverPlot.CoordY;
            isUnlocked = !serverPlot.Locked;

            if (serverPlot.ActivePlanting != null)
            {
                crop ??= new CropInstance();
                crop.SyncFromServer(serverPlot.ActivePlanting, totalStages);
                isPendingServer = string.Equals(serverPlot.ActivePlanting.Status, "PENDING_ITEMS", StringComparison.OrdinalIgnoreCase);
                soilState = serverPlot.ActivePlanting.Watered ? SoilState.Watered : SoilState.Growing;
                if (crop.IsReady) soilState = SoilState.Ready;
                if (crop.IsWithered) soilState = SoilState.Withered;
            }
            else
            {
                crop = null;
                isPendingServer = false;
                soilState = ParseBareSoilState(serverPlot.SoilState, soilState);
            }
        }

        private static SoilState ParseBareSoilState(string value, SoilState fallback)
        {
            if (string.Equals(value, "EMPTY", StringComparison.OrdinalIgnoreCase)) return SoilState.Empty;
            if (string.Equals(value, "TILLED", StringComparison.OrdinalIgnoreCase)) return SoilState.Tilled;
            if (string.Equals(value, "WATERED", StringComparison.OrdinalIgnoreCase)) return SoilState.Watered;
            return fallback == SoilState.Growing || fallback == SoilState.Ready || fallback == SoilState.Withered
                ? SoilState.Tilled
                : fallback;
        }

        public void SetPending(bool pending) => isPendingServer = pending;
        public void Till() { if (soilState == SoilState.Empty) soilState = SoilState.Tilled; }
        public void Water(long gameMinute)
        {
            if (soilState == SoilState.Tilled || soilState == SoilState.Growing) soilState = SoilState.Watered;
            crop?.Water(gameMinute);
        }
        public void Plant(string cropCode, long gameMinute)
        {
            crop = new CropInstance(cropCode, isGreenhouse, gameMinute);
            soilState = SoilState.Growing;
        }
        public void ClearCrop() { crop = null; soilState = SoilState.Tilled; isPendingServer = false; }
        public void SetSoilState(SoilState state) => soilState = state;
    }
}
