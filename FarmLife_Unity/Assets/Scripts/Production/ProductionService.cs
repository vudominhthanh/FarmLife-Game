using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Production
{
    /// <summary>
    /// Backend client for World Service Crafting API (/api/v1/farms/{farmId}/crafts).
    /// </summary>
    public class ProductionService : MonoBehaviour
    {
        public List<CraftQueueResponse> ServerQueue { get; private set; } = new();
        public List<RecipeCatalogDto> ServerRecipes { get; private set; } = new();
        public string MachineObjectId { get; private set; }

        public async Task LoadMachineAndQueueAsync()
        {
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId) || ApiClient.Instance == null)
                return;

            var recipesTask = ApiClient.Instance.GetAsync<List<RecipeCatalogDto>>(ApiEndpoints.RecipesCatalog);
            var objectsTask = ApiClient.Instance.GetAsync<List<PlacedObjectResponse>>(ApiEndpoints.FarmObjects(farmId));
            var queueTask = ApiClient.Instance.GetAsync<List<CraftQueueResponse>>(ApiEndpoints.FarmCrafts(farmId));
            await Task.WhenAll(recipesTask, objectsTask, queueTask);

            if (recipesTask.Result.IsSuccess && recipesTask.Result.Data != null)
            {
                ServerRecipes = recipesTask.Result.Data;
            }

            if (objectsTask.Result.IsSuccess && objectsTask.Result.Data != null)
            {
                var machine = objectsTask.Result.Data.Find(o =>
                    string.Equals(o.ObjectType, "MACHINE", System.StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(o.ObjectCode) && o.ObjectCode.Contains("windmill")));
                if (machine != null) MachineObjectId = machine.ObjectId;
            }

            if (queueTask.Result.IsSuccess && queueTask.Result.Data != null)
            {
                ServerQueue = queueTask.Result.Data;
            }
        }

        public async Task<ApiResult<CraftQueueResponse>> CollectCraftAsync(string queueId)
        {
            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId) || string.IsNullOrEmpty(queueId) || ApiClient.Instance == null)
                return ApiResult<CraftQueueResponse>.Fail(0, null, "No farm or queue ID", true);

            var res = await ApiClient.Instance.PostAsync<object, CraftQueueResponse>(
                ApiEndpoints.CraftCollect(farmId, queueId), null);
            if (res.IsSuccess) await LoadMachineAndQueueAsync();
            return res;
        }

        public async Task<ApiResult<CraftQueueResponse>> StartCraftAsync(string recipeCode, int qty = 1)
        {
            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId) || string.IsNullOrEmpty(MachineObjectId) || ApiClient.Instance == null)
            {
                return ApiResult<CraftQueueResponse>.Fail(0, null, "No machine object registered on farm", true);
            }

            var req = new CraftRequest
            {
                MachineObjectId = MachineObjectId,
                RecipeCode = recipeCode,
                Quantity = qty
            };

            var res = await ApiClient.Instance.PostAsync<CraftRequest, CraftQueueResponse>(ApiEndpoints.FarmCrafts(farmId), req);
            if (res.IsSuccess) await LoadMachineAndQueueAsync();
            return res;
        }
    }
}
