using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using Newtonsoft.Json;
using UnityEngine;

namespace FarmLife.Farming
{
    /// <summary>
    /// Backend communication for World Service (/api/v1/farms, /plots, /plant, /water, /harvest, /actions/sync).
    /// </summary>
    public class FarmingService : MonoBehaviour
    {
        public string ActiveFarmId { get; private set; }
        public FarmResponse ActiveFarm { get; private set; }
        public List<PlotResponse> ServerPlots { get; private set; } = new();
        public List<CropCatalogDto> ServerCropsCatalog { get; private set; } = new();

        public void RegisterRealtimeHandlers()
        {
            if (StompClient.Instance != null)
            {
                StompClient.Instance.Subscribe(ApiEndpoints.WsQueueFarm, HandleReservationResolved);
            }
        }

        private void HandleReservationResolved(string json)
        {
            try
            {
                var evt = JsonConvert.DeserializeObject<ReservationResolvedEventDto>(json);
                if (evt == null) return;

                if (!evt.Success)
                {
                    GameEvents.TriggerNotification("Hành động bị từ chối", evt.FailureReason ?? "Không đủ nguyên liệu!");
                }

                // Refresh farm plots from server to reflect confirmed or rolled-back state
                _ = FetchPlotsAsync();
                if (!string.IsNullOrEmpty(evt.RefId))
                {
                    GameEvents.TriggerPlotSyncConfirmed(evt.RefId);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FarmingService] WS parse error: {ex.Message}");
            }
        }

        public async Task<FarmResponse> FetchMyFarmAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return null;

            var catalogTask = ApiClient.Instance.GetAsync<List<CropCatalogDto>>(ApiEndpoints.CropsCatalog);
            var farmTask = ApiClient.Instance.GetAsync<FarmResponse>(ApiEndpoints.FarmMe);
            await Task.WhenAll(catalogTask, farmTask);

            if (catalogTask.Result.IsSuccess && catalogTask.Result.Data != null)
            {
                ServerCropsCatalog = catalogTask.Result.Data;
            }

            var res = farmTask.Result;
            if (res.IsSuccess && res.Data != null)
            {
                ActiveFarm = res.Data;
                ActiveFarmId = res.Data.FarmId;
                AuthManager.SetFarmId(ActiveFarmId);
                await FetchPlotsAsync();
            }
            return ActiveFarm;
        }

        public async Task<List<PlotResponse>> FetchPlotsAsync()
        {
            if (string.IsNullOrEmpty(ActiveFarmId) || ApiClient.Instance == null) return ServerPlots;

            var res = await ApiClient.Instance.GetAsync<List<PlotResponse>>(ApiEndpoints.FarmPlots(ActiveFarmId));
            if (res.IsSuccess && res.Data != null)
            {
                ServerPlots = res.Data;
                GameEvents.TriggerFarmSynced();
            }
            return ServerPlots;
        }

        public async Task<ApiResult<PlotResponse>> TillPlotAsync(string plotId)
        {
            if (string.IsNullOrEmpty(ActiveFarmId) || ApiClient.Instance == null)
                return ApiResult<PlotResponse>.Fail(0, null, "No farm loaded", true);

            var res = await ApiClient.Instance.PostAsync<object, PlotResponse>(
                ApiEndpoints.PlotTill(ActiveFarmId, plotId), null
            );
            if (res.IsSuccess && res.Data != null) ReplaceServerPlot(res.Data);
            return res;
        }

        public async Task<ApiResult<ActivePlantingResponse>> PlantCropAsync(string plotId, string cropCode)
        {
            if (string.IsNullOrEmpty(ActiveFarmId) || ApiClient.Instance == null)
                return ApiResult<ActivePlantingResponse>.Fail(0, null, "No farm loaded", true);

            return await ApiClient.Instance.PostAsync<PlantCropRequest, ActivePlantingResponse>(
                ApiEndpoints.PlotPlant(ActiveFarmId, plotId),
                new PlantCropRequest { CropCode = cropCode }
            );
        }

        public async Task<ApiResult<PlotResponse>> WaterPlotAsync(string plotId)
        {
            if (string.IsNullOrEmpty(ActiveFarmId) || ApiClient.Instance == null)
                return ApiResult<PlotResponse>.Fail(0, null, "No farm loaded", true);

            var res = await ApiClient.Instance.PostAsync<object, PlotResponse>(
                ApiEndpoints.PlotWater(ActiveFarmId, plotId), null
            );
            if (res.IsSuccess && res.Data != null) ReplaceServerPlot(res.Data);
            return res;
        }

        public async Task<ApiResult<HarvestResponse>> HarvestCropAsync(string plotId)
        {
            if (string.IsNullOrEmpty(ActiveFarmId) || ApiClient.Instance == null)
                return ApiResult<HarvestResponse>.Fail(0, null, "No farm loaded", true);

            return await ApiClient.Instance.PostAsync<object, HarvestResponse>(
                ApiEndpoints.PlotHarvest(ActiveFarmId, plotId), null
            );
        }

        public async Task<ApiResult<PlotResponse>> ClearPlotAsync(string plotId)
        {
            if (string.IsNullOrEmpty(ActiveFarmId) || ApiClient.Instance == null)
                return ApiResult<PlotResponse>.Fail(0, null, "No farm loaded", true);

            var res = await ApiClient.Instance.PostAsync<object, PlotResponse>(
               ApiEndpoints.PlotClear(ActiveFarmId, plotId), null
            );
            if (res.IsSuccess && res.Data != null) ReplaceServerPlot(res.Data);
            return res;
        }

        private void ReplaceServerPlot(PlotResponse updated)
        {
            if (updated == null || string.IsNullOrEmpty(updated.PlotId)) return;
            int index = ServerPlots.FindIndex(p => p != null && p.PlotId == updated.PlotId);
            if (index >= 0) ServerPlots[index] = updated;
            else ServerPlots.Add(updated);
        }

        public async Task<bool> SyncOfflineActionsAsync(List<ReplayActionDto> actions)
        {
            if (actions == null || actions.Count == 0 || ApiClient.Instance == null) return false;
            var res = await ApiClient.Instance.PostAsync<SyncReplayRequest, SyncReplayResponse>(
                ApiEndpoints.FarmActionsSync,
                new SyncReplayRequest { Actions = actions }
            );
            return res.IsSuccess;
        }
    }
}
