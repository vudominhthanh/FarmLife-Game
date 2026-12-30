using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Inventory;
using FarmLife.TimeSystem;
using UnityEngine;

namespace FarmLife.Farming
{
    /// <summary>
    /// Coordinates farming actions (till, plant, water, harvest, clear) on CropPlots.
    /// Sends requests to Backend first in online mode, and updates visuals only upon server confirmation.
    /// Preserves PlayerFarming.cs.meta GUID compatibility.
    /// </summary>
    public class FarmingController : MonoBehaviour
    {
        public static FarmingController Instance { get; private set; }

        [Header("Catalog")]
        [SerializeField] private CropDatabase cropDatabase;

        private readonly Dictionary<string, CropPlot> plotViews = new();
        private static readonly Dictionary<string, PlotState> offlinePlotStates = new();
        private readonly Dictionary<string, CropData> cropCatalog = new();

        private FarmingService service;
        public FarmingService Service => service;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureService();
            LoadCatalog();
        }

        private void OnEnable()
        {
            GameEvents.OnFarmSynced += SyncPlotsFromServer;
            GameEvents.OnTimeAdvanced += HandleTimeAdvanced;
            GameEvents.OnDayChanged += HandleDayChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnFarmSynced -= SyncPlotsFromServer;
            GameEvents.OnTimeAdvanced -= HandleTimeAdvanced;
            GameEvents.OnDayChanged -= HandleDayChanged;
        }

        public void BindService(FarmingService fService)
        {
            service = fService;
            RegisterScenePlots();
        }

        private void EnsureService()
        {
            if (service == null)
            {
                service = GetComponent<FarmingService>();
                if (service == null) service = gameObject.AddComponent<FarmingService>();
            }
        }

        private void LoadCatalog()
        {
            if (cropDatabase == null) cropDatabase = Resources.Load<CropDatabase>("CropDatabase");
            if (cropDatabase != null)
            {
                foreach (var c in cropDatabase.AllCrops)
                {
                    if (c != null) cropCatalog[c.CropCode] = c;
                }
            }
        }

        public void RegisterCropData(CropData data)
        {
            if (data != null) cropCatalog[data.CropCode] = data;
        }

        public CropData GetCropData(string cropCode)
        {
            if (string.IsNullOrEmpty(cropCode)) return null;
            cropCatalog.TryGetValue(cropCode, out var c);
            return c;
        }

        public CropData FindCropBySeed(ItemDefinition seed)
        {
            if (seed == null) return null;
            foreach (var kvp in cropCatalog)
            {
                if (kvp.Value.SeedItem == seed || kvp.Value.SeedItemCode == seed.ItemCode) return kvp.Value;
            }
            return cropDatabase != null ? cropDatabase.GetCropBySeed(seed) : null;
        }

        public void RegisterScenePlots()
        {
            var found = FindObjectsByType<CropPlot>(FindObjectsInactive.Exclude);
            System.Array.Sort(found, (a, b) => string.CompareOrdinal(a.name, b.name));
            plotViews.Clear();
            for (int i = 0; i < found.Length; i++)
            {
                bool offline = !AuthManager.IsLoggedIn || AuthManager.IsOfflineMode;
                if (offline && offlinePlotStates.TryGetValue(found[i].name, out var savedState))
                    found[i].InitializePlot(this, savedState);
                else
                    found[i].InitializePlot(this);

                if (offline)
                    offlinePlotStates[found[i].name] = found[i].PlotState;
                string key = string.IsNullOrEmpty(found[i].PlotId) || plotViews.ContainsKey(found[i].PlotId)
                    ? $"{found[i].name}_{i}"
                    : found[i].PlotId;
                plotViews[key] = found[i];
            }
            Debug.Log($"[Farming] Scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} views={found.Length} serverPlots={service?.ServerPlots?.Count ?? 0} farmId={service?.ActiveFarmId}");
            SyncPlotsFromServer();

            int plantedServer = 0;
            int viewsWithCrop = 0;
            int missingCropData = 0;
            string sampleCrop = "";

            if (service?.ServerPlots != null)
            {
                foreach (var p in service.ServerPlots)
                {
                    if (p.ActivePlanting == null) continue;
                    plantedServer++;
                    sampleCrop = p.ActivePlanting.CropCode;
                    if (GetCropData(p.ActivePlanting.CropCode) == null)
                        missingCropData++;
                }
            }

            foreach (var view in found)
            {
                if (view != null && view.PlotState?.Crop != null)
                    viewsWithCrop++;
            }

            string samplePlotId = service?.ServerPlots != null && service.ServerPlots.Count > 0
                ? service.ServerPlots[0].PlotId
                : "";

            Debug.Log($"[Farming] Scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} views={found.Length} serverPlots={service?.ServerPlots?.Count ?? 0} plantedServer={plantedServer} viewsWithCrop={viewsWithCrop} missingCropData={missingCropData} sampleCrop={sampleCrop} catalog={cropCatalog.Count} plotViews={plotViews.Count} samplePlotId={samplePlotId}");
        }

        public void SyncPlotsFromServer()
        {
            if (service == null) return;

            if (service.ServerCropsCatalog != null)
            {
                foreach (var c in service.ServerCropsCatalog)
                {
                    if (c == null || string.IsNullOrEmpty(c.CropCode)) continue;
                    if (!cropCatalog.ContainsKey(c.CropCode))
                    {
                        var runtime = CropData.CreateRuntime(
                            c.CropCode, c.Name, c.SeedItemCode, c.HarvestItemCode,
                            c.StageDurations != null ? c.StageDurations.ToArray() : new[] { 15, 20, 30 },
                            c.MinYield, c.MaxYield, c.RegrowSec.HasValue && c.RegrowSec.Value > 0
                        );
                        cropCatalog[c.CropCode] = runtime;
                    }
                }
            }

            if (service.ServerPlots == null || service.ServerPlots.Count == 0) return;

            var allViews = new List<CropPlot>(plotViews.Values);
            allViews.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            if (allViews.Count == service.ServerPlots.Count)
            {
                for (int i = 0; i < allViews.Count; i++)
                {
                    BindServerPlotToView(allViews[i], service.ServerPlots[i]);
                }
                return;
            }

            var boundViews = new HashSet<CropPlot>();
            var unmatchedServer = new List<PlotResponse>();

            foreach (var serverPlot in service.ServerPlots)
            {
                if (plotViews.TryGetValue(serverPlot.PlotId, out var matched) && matched != null && !boundViews.Contains(matched))
                {
                    int stages = serverPlot.ActivePlanting != null ? (GetCropData(serverPlot.ActivePlanting.CropCode)?.TotalStages ?? 6) : 6;
                    matched.PlotState.SyncFromServer(serverPlot, stages);
                    matched.UpdateVisuals();
                    boundViews.Add(matched);
                }
                else
                {
                    unmatchedServer.Add(serverPlot);
                }
            }

            if (unmatchedServer.Count == 0) return;

            var coordLookup = new Dictionary<long, CropPlot>();
            for (int i = 0; i < allViews.Count; i++)
            {
                var v = allViews[i];
                if (v == null || boundViews.Contains(v) || v.IsGreenhouse) continue;
                long key = PlotCoordKey(Mathf.FloorToInt(v.transform.position.x), Mathf.FloorToInt(v.transform.position.y));
                if (!coordLookup.ContainsKey(key)) coordLookup[key] = v;
            }

            var stillUnmatched = new List<PlotResponse>();
            foreach (var serverPlot in unmatchedServer)
            {
                long key = PlotCoordKey(serverPlot.CoordX, serverPlot.CoordY);
                if (coordLookup.TryGetValue(key, out var coordView) && !boundViews.Contains(coordView))
                {
                    BindServerPlotToView(coordView, serverPlot);
                    boundViews.Add(coordView);
                }
                else
                {
                    stillUnmatched.Add(serverPlot);
                }
            }

            if (stillUnmatched.Count > 0)
            {
                var freeViews = new List<CropPlot>();
                for (int i = 0; i < allViews.Count; i++)
                {
                    if (allViews[i] != null && !boundViews.Contains(allViews[i]))
                        freeViews.Add(allViews[i]);
                }

                int count = Mathf.Min(stillUnmatched.Count, freeViews.Count);
                for (int i = 0; i < count; i++)
                {
                    BindServerPlotToView(freeViews[i], stillUnmatched[i]);
                    boundViews.Add(freeViews[i]);
                }
            }
        }

        private static long PlotCoordKey(int x, int y) => ((long)x << 32) ^ (uint)y;

        private void BindServerPlotToView(CropPlot view, PlotResponse serverPlot)
        {
            if (view == null || serverPlot == null) return;
            var staleKeys = new List<string>();
            foreach (var kv in plotViews)
            {
                if (kv.Value == view) staleKeys.Add(kv.Key);
            }
            for (int i = 0; i < staleKeys.Count; i++) plotViews.Remove(staleKeys[i]);

            view.SetServerPlotId(serverPlot.PlotId);
            int stages = serverPlot.ActivePlanting != null ? (GetCropData(serverPlot.ActivePlanting.CropCode)?.TotalStages ?? 6) : 6;
            view.PlotState.SyncFromServer(serverPlot, stages);
            if (serverPlot.ActivePlanting != null)
                Debug.Log($"[BindPlot] view={view.name} serverCrop={serverPlot.ActivePlanting.CropCode} stateCrop={view.PlotState.Crop?.CropCode}");//?
            plotViews[serverPlot.PlotId] = view;
            view.UpdateVisuals();
        }

        public async void ExecutePlotAction(CropPlot plot, ItemDefinition heldDef, InventoryController invCtrl, EnergyController energyCtrl)
        {
            if (plot == null || plot.PlotState == null) return;
            var state = plot.PlotState;

            if (!state.IsUnlocked)
            {
                GameEvents.TriggerNotification("Ô đất bị khóa", "Bạn cần mở khóa ô đất này trước.");
                return;
            }

            // 1. Cây héo -> Dọn sạch
            if (state.IsWithered)
            {
                if (heldDef == null || heldDef.ToolType == ToolType.Sickle)
                {
                    if (energyCtrl != null && !energyCtrl.CanPerformAction(GameConstants.CLEAR_WITHERED_ENERGY_COST)) return;
                    if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null && !string.IsNullOrEmpty(service.ActiveFarmId))
                    {
                        var clrRes = await service.ClearPlotAsync(state.PlotId);
                        if (!clrRes.IsSuccess)
                        {
                            GameEvents.TriggerNotification("Dọn đất thất bại", clrRes.FriendlyErrorMessage);
                            return;
                        }
                        if (clrRes.Data != null) state.SyncFromServer(clrRes.Data);
                        else state.ClearCrop();
                    }
                    else
                    {
                        state.ClearCrop();
                    }
                    energyCtrl?.TrySpend(GameConstants.CLEAR_WITHERED_ENERGY_COST);
                    plot.UpdateVisuals();
                    GameEvents.TriggerPlotCleared(state.PlotId);
                }
                else
                {
                    GameEvents.TriggerNotification("Cần dùng Liềm", "Hãy cầm Liềm để dọn cây héo.");
                }
                return;
            }

            // 2. Cây đã chín -> Thu hoạch (BE authoritative)
            if (state.IsReady)
            {
                if (energyCtrl != null && !energyCtrl.CanPerformAction(GameConstants.HARVEST_ENERGY_COST))
                {
                    GameEvents.TriggerNotification("Hết năng lượng", "Hãy về giường ngủ để hồi phục!");
                    return;
                }

                if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null && !string.IsNullOrEmpty(service.ActiveFarmId))
                {
                    var res = await service.HarvestCropAsync(state.PlotId);
                    if (!res.IsSuccess)
                    {
                        GameEvents.TriggerNotification("Thu hoạch thất bại", res.FriendlyErrorMessage);
                        return;
                    }

                    energyCtrl?.TrySpend(GameConstants.HARVEST_ENERGY_COST);
                    state.ClearCrop();
                    plot.UpdateVisuals();
                    if (res.Data != null)
                    {
                        GameEvents.TriggerCropHarvested(state.PlotId, res.Data.HarvestItemCode, res.Data.Quantity, state.IsGreenhouse);
                        GameEvents.TriggerNotification("Thu hoạch thành công", $"+{res.Data.Quantity}x {res.Data.HarvestItemCode} (+{res.Data.ExpGained} XP)");
                        if (invCtrl != null && invCtrl.Service != null) await invCtrl.Service.FetchInventoryAsync();
                        await service.FetchPlotsAsync();
                    }
                }
                else
                {
                    // Offline fallback
                    var def = GetCropData(state.Crop.CropCode);
                    if (def == null) return;
                    energyCtrl?.TrySpend(GameConstants.HARVEST_ENERGY_COST);
                    int qty = Random.Range(def.MinYield, def.MaxYield + 1);
                    invCtrl?.AddItemToBackpack(def.HarvestItemCode, qty, out _);
                    if (def.RegrowAfterHarvest) state.Crop.ResetForRegrowth(def.RegrowToStage);
                    else state.ClearCrop();
                    plot.UpdateVisuals();
                    GameEvents.TriggerCropHarvested(state.PlotId, def.CropCode, qty, state.IsGreenhouse);
                }
                return;
            }

            // 3. Cuốc đất
            if (heldDef != null && heldDef.ToolType == ToolType.Hoe && state.SoilState == SoilState.Empty)
            {
                if (energyCtrl != null && !energyCtrl.CanPerformAction(GameConstants.TILL_ENERGY_COST)) return;

                if (!state.IsGreenhouse && AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null && !string.IsNullOrEmpty(service.ActiveFarmId))
                {
                    var res = await service.TillPlotAsync(state.PlotId);
                    if (!res.IsSuccess)
                    {
                        GameEvents.TriggerNotification("Cuốc đất thất bại", res.FriendlyErrorMessage);
                        return;
                    }
                    if (res.Data != null) state.SyncFromServer(res.Data);
                    else state.Till();
                }
                else
                {
                    state.Till();
                }

                energyCtrl?.TrySpend(GameConstants.TILL_ENERGY_COST);
                plot.UpdateVisuals();
                GameEvents.TriggerPlotCleared(state.PlotId);
                return;
            }

            // 4. Tưới nước
            if (heldDef != null && heldDef.ToolType == ToolType.WateringCan)
            {
                if (!state.IsGreenhouse && state.Crop == null && state.SoilState == SoilState.Empty)
                {
                    GameEvents.TriggerNotification("Chưa cuốc đất", "Hãy dùng Cuốc (Hoe) xới đất trước khi tưới!");
                    return;
                }
                if (energyCtrl != null && !energyCtrl.CanPerformAction(GameConstants.WATER_ENERGY_COST)) return;

                if (!state.IsGreenhouse && AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null && !string.IsNullOrEmpty(service.ActiveFarmId))
                {
                    var res = await service.WaterPlotAsync(state.PlotId);
                    if (!res.IsSuccess)
                    {
                        GameEvents.TriggerNotification("Không thể tưới", res.FriendlyErrorMessage);
                        return;
                    }
                    if (res.Data != null) state.SyncFromServer(res.Data);
                }

                long min = TimeController.Instance != null ? TimeController.Instance.CurrentMinute : 0;
                state.Water(min);
                energyCtrl?.TrySpend(GameConstants.WATER_ENERGY_COST);
                plot.UpdateVisuals();
                GameEvents.TriggerPlotWatered(state.PlotId);
                return;
            }

            // 5. Gieo hạt
            if (heldDef != null && heldDef.Category == ItemType.Seed)
            {
                if (state.IsOccupied)
                {
                    GameEvents.TriggerNotification("Ô đất đã có cây", "Ô đất này đang trồng cây rồi.");
                    return;
                }

                if (!state.IsGreenhouse && state.SoilState == SoilState.Empty)
                {
                    GameEvents.TriggerNotification("Chưa cuốc đất", "Hãy dùng Cuốc (Hoe) xới đất trước!");
                    return;
                }

                var cropDef = FindCropBySeed(heldDef);
                if (cropDef == null)
                {
                    GameEvents.TriggerNotification("Lỗi hạt giống", "Không tìm thấy dữ liệu cây trồng cho hạt giống này.");
                    return;
                }

                Season season = TimeController.Instance != null ? TimeController.Instance.CurrentSeason : Season.Spring;
                if (!state.IsGreenhouse && !cropDef.IsSeasonSuitable(season))
                {
                    GameEvents.TriggerNotification("Sai mùa vụ", $"{cropDef.DisplayName} không hợp mùa này (trừ Nhà Kính)!");
                    return;
                }

                if (energyCtrl != null && !energyCtrl.CanPerformAction(GameConstants.PLANT_ENERGY_COST)) return;

                if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null && !string.IsNullOrEmpty(service.ActiveFarmId))
                {
                    state.SetPending(true);
                    plot.UpdateVisuals();

                    var res = await service.PlantCropAsync(state.PlotId, cropDef.CropCode);
                    if (!res.IsSuccess)
                    {
                        state.SetPending(false);
                        plot.UpdateVisuals();
                        GameEvents.TriggerNotification("Gieo hạt thất bại", res.FriendlyErrorMessage);
                        return;
                    }

                    if (res.Data != null)
                    {
                        state.Plant(res.Data.CropCode, 0);
                        state.Crop?.SyncFromServer(res.Data, cropDef.TotalStages);
                    }
                    state.SetPending(true); 
                    energyCtrl?.TrySpend(GameConstants.PLANT_ENERGY_COST);
                    plot.UpdateVisuals();
                    GameEvents.TriggerCropPlanted(state.PlotId, cropDef.CropCode, state.IsGreenhouse);
                }
                else
                {
                    long min = TimeController.Instance != null ? TimeController.Instance.CurrentMinute : 0;
                    energyCtrl?.TrySpend(GameConstants.PLANT_ENERGY_COST);
                    state.Plant(cropDef.CropCode, min);
                    invCtrl?.ConsumeSelectedHotbarItem(1);
                    plot.UpdateVisuals();
                    GameEvents.TriggerCropPlanted(state.PlotId, cropDef.CropCode, state.IsGreenhouse);
                }
            }
        }

        private void HandleTimeAdvanced(int min, int h, int d, Season s, int y, WeatherType w)
        {
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
            {
                foreach (var kvp in plotViews)
                {
                    var p = kvp.Value;
                    if (p.PlotState?.Crop == null) continue;
                    var def = GetCropData(p.PlotState.Crop.CropCode);
                    int stages = def != null ? def.TotalStages : 3;
                    p.PlotState.Crop.RefreshOnlineProgress(stages);
                    p.UpdateVisuals();
                }
                return;
            }

            foreach (var kvp in plotViews)
            {
                var p = kvp.Value;
                if (p.PlotState?.Crop == null) continue;
                var def = GetCropData(p.PlotState.Crop.CropCode);
                p.PlotState.Crop.AdvanceGrowth(1, def);
                p.UpdateVisuals();
            }
        }

        private void HandleDayChanged(int day, Season season, int year)
        {
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
            {
                _ = service?.FetchPlotsAsync();
                return;
            }

            WeatherType weather = TimeController.Instance != null ? TimeController.Instance.CurrentWeather : WeatherType.Sunny;
            long min = TimeController.Instance != null ? TimeController.Instance.CurrentMinute : 0;

            foreach (var kvp in plotViews)
            {
                var st = kvp.Value.PlotState;
                if (st == null || !st.IsUnlocked) continue;
                if (!st.IsGreenhouse && (weather == WeatherType.Rainy || weather == WeatherType.Stormy)) st.Water(min);
                else st.Crop?.DrainDailyMoisture();
                kvp.Value.UpdateVisuals();
            }
        }
    }
}
