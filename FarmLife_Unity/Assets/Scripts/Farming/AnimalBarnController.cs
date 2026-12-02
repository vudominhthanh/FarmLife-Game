using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Farming
{
    public class AnimalBarnController : MonoBehaviour
    {
        public List<AnimalResponse> Animals { get; private set; } = new();

        public async Task LoadAnimalsAsync()
        {
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return;

            var res = await ApiClient.Instance.GetAsync<List<AnimalResponse>>(ApiEndpoints.FarmAnimals(farmId));
            if (res.IsSuccess && res.Data != null)
            {
                Animals = res.Data;
            }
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
