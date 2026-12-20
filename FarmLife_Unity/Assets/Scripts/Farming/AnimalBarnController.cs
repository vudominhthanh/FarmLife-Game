using FarmLife.Core;
using FarmLife.Core.Network;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace FarmLife.Farming
{
    public class BuyAnimalRequest
    {
        [JsonProperty("animalTypeCode")] public string AnimalTypeCode;
    }

    public class AnimalBarnController : MonoBehaviour
    {
        public List<AnimalResponse> Animals { get; private set; } = new();
        public static event System.Action<List<AnimalResponse>> AnimalsChanged;
        public static event System.Action<string> HousingFed;

        public async Task LoadAnimalsAsync()
        {
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId)) return;

            var res = await ApiClient.EnsureExists().GetAsync<List<AnimalResponse>>(ApiEndpoints.FarmAnimals(farmId));
            if (res.IsSuccess && res.Data != null)
            {
                Animals = res.Data;
                AnimalsChanged?.Invoke(Animals);
            }
        }

        public async Task<bool> BuyAnimalAsync(string animalTypeCode)
        {
            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId)) return false;
            var body = new BuyAnimalRequest { AnimalTypeCode = animalTypeCode };
            var res = await ApiClient.EnsureExists().PostAsync<BuyAnimalRequest, AnimalResponse>(
                $"/api/v1/farms/{farmId}/animals/buy", body);
            if (res.IsSuccess && res.Data != null)
            {
                GameEvents.TriggerNotification("Chăn nuôi", $"Đang mua {res.Data.Name}, chờ trừ vàng...");

                int beforeCount = Animals.Count(a => a.AnimalTypeCode == animalTypeCode);
                for (int i = 0; i < 10; i++)
                {
                    await Task.Delay(500);
                    await LoadAnimalsAsync();
                    if (GameManager.Instance != null)
                        await GameManager.Instance.LevelController.RefreshWalletAsync();

                    int afterCount = Animals.Count(a => a.AnimalTypeCode == animalTypeCode);
                    if (afterCount > beforeCount) break;
                }
                await Task.Delay(1500);
                await LoadAnimalsAsync();

                return true;
            }
            GameEvents.TriggerNotification("Không thể mua", res.FriendlyErrorMessage);
            return false;
        }

        public async Task<bool> FeedHousingAsync(string animalTypeCode)
        {
            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId)) return false;
            var res = await ApiClient.EnsureExists().PostAsync<object, List<AnimalResponse>>(
                $"/api/v1/farms/{farmId}/animals/housing/{animalTypeCode}/feed-all", null);
            if (res.IsSuccess && res.Data != null)
            {
                GameEvents.TriggerNotification("Máng ăn", "Đã đổ đầy thức ăn cho cả chuồng.");
                await Task.Delay(1500);
                await LoadAnimalsAsync();
                HousingFed?.Invoke(animalTypeCode);
                return true;
            }
            GameEvents.TriggerNotification("Không thể cho ăn", res.FriendlyErrorMessage);
            return false;
        }

        public async Task<bool> FeedAnimalAsync(string animalId)
        {
            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return false;

            var res = await ApiClient.Instance.PostAsync<object, AnimalResponse>(ApiEndpoints.AnimalFeed(farmId, animalId), null);
            if (res.IsSuccess && res.Data != null)
            {
                GameEvents.TriggerNotification("Chăn nuôi", $"Đã cho {res.Data.Name} ăn!");
                await LoadAnimalsAsync();
                return true;
            }
            GameEvents.TriggerNotification("Không thể cho ăn", res.FriendlyErrorMessage);
            return false;
        }

        public async Task<bool> CollectProductAsync(string animalId)
        {
            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return false;

            var res = await ApiClient.Instance.PostAsync<object, CollectProductResponse>(ApiEndpoints.AnimalCollect(farmId, animalId), null);
            if (res.IsSuccess && res.Data != null)
            {
                GameEvents.TriggerNotification("Thu hoạch chuồng trại", $"+{res.Data.Quantity}x {res.Data.ProductItemCode} (+{res.Data.ExpGained} XP)");
                await LoadAnimalsAsync();
                return true;
            }
            GameEvents.TriggerNotification("Chưa thể thu hoạch", res.FriendlyErrorMessage);
            return false;
        }
    }
}
