using FarmLife.Core;
using FarmLife.Core.Network;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using FarmLife.Core.Network;
using FarmLife.Inventory;
using System;

namespace FarmLife.Farming
{
    public class BuyAnimalRequest
    {
        [JsonProperty("animalTypeCode")] public string AnimalTypeCode;
    }

    public class AnimalBarnController : MonoBehaviour
    {
        //public List<AnimalResponse> Animals { get; private set; } = new();
        private static List<AnimalResponse> animals = new();
        private static bool offlineLoaded;
        private const string OfflineAnimalsKey = "farmlife_offline_animals_v1";

        public List<AnimalResponse> Animals => animals;

        [Serializable]
        private class OfflineAnimalSave
        {
            public List<AnimalResponse> Animals = new();
        }

        private static bool IsOffline =>
            !AuthManager.IsLoggedIn || AuthManager.IsOfflineMode;

        private void EnsureOfflineLoaded()
        {
            if (offlineLoaded) return;
            offlineLoaded = true;

            string json = PlayerPrefs.GetString(OfflineAnimalsKey, "");
            if (string.IsNullOrEmpty(json)) return;

            var save = JsonUtility.FromJson<OfflineAnimalSave>(json);
            if (save?.Animals != null) animals = save.Animals;
        }

        private void SaveOfflineAnimals()
        {
            var save = new OfflineAnimalSave { Animals = animals };
            PlayerPrefs.SetString(OfflineAnimalsKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        public static event System.Action<List<AnimalResponse>> AnimalsChanged;
        public static event System.Action<string> HousingFed;

        public async Task LoadAnimalsAsync()
        {
            //string farmId = AuthManager.FarmId;
            //if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId)) return;

            if (IsOffline)
            {
                EnsureOfflineLoaded();
                AnimalsChanged?.Invoke(Animals);
                return;
            }

            string farmId = AuthManager.FarmId;
            if (string.IsNullOrEmpty(farmId)) return;

            var res = await ApiClient.EnsureExists().GetAsync<List<AnimalResponse>>(ApiEndpoints.FarmAnimals(farmId));
            if (res.IsSuccess && res.Data != null)
            {
                //Animals = res.Data;
                animals = res.Data;
                AnimalsChanged?.Invoke(Animals);
            }
        }

        public async Task<bool> BuyAnimalAsync(string animalTypeCode)
        {

            if (IsOffline)
            {
                EnsureOfflineLoaded();

                bool isCow = animalTypeCode == "cow";
                if (!isCow && animalTypeCode != "chicken") return false;

                int price = isCow ? 500 : 100;
                int capacity = isCow ? 4 : 6;
                int current = Animals.Count(a => a.AnimalTypeCode == animalTypeCode);

                if (current >= capacity)
                {
                    GameEvents.TriggerNotification("Chuồng đã đầy",
                        $"Chuồng {(isCow ? "bò" : "gà")} đã đủ {capacity} con.");
                    return false;
                }

                var wallet = GameManager.Instance?.LevelController?.Wallet;
                if (wallet == null || !wallet.DeductCoins(price))
                {
                    GameEvents.TriggerNotification("Không đủ tiền",
                        $"Cần {price} vàng để mua {(isCow ? "bò" : "gà")}.");
                    return false;
                }

                var animal = new AnimalResponse
                {
                    AnimalId = Guid.NewGuid().ToString("N"),
                    PlayerId = "offline",
                    HousingObjectId = isCow ? "offline_cow_barn" : "offline_chicken_coop",
                    AnimalTypeCode = animalTypeCode,
                    Name = $"{(isCow ? "Bò" : "Gà")} {current + 1}",
                    AgeSec = 0,
                    Hunger = 50,
                    Happiness = 50,
                    Stage = "ADULT",
                    LastFedAt = null,
                    LastProductAt = null
                };

                animals.Add(animal);
                SaveOfflineAnimals();
                AnimalsChanged?.Invoke(Animals);
                GameEvents.TriggerNotification("Chăn nuôi",
                    $"Đã mua {animal.Name} (-{price} vàng).");
                return true;
            }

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
            if (IsOffline)
            {
                EnsureOfflineLoaded();
                var mine = Animals
                    .Where(a => a.AnimalTypeCode == animalTypeCode)
                    .ToList();

                if (mine.Count == 0)
                {
                    GameEvents.TriggerNotification("Máng ăn", "Chuồng chưa có con vật nào.");
                    return false;
                }

                var inventory = InventoryController.Instance;
                if (inventory?.Backpack == null ||
                    !inventory.Backpack.RemoveItem("item_animal_feed", mine.Count))
                {
                    GameEvents.TriggerNotification("Máng ăn",
                        $"Cần {mine.Count} thức ăn gia súc cho cả chuồng.");
                    return false;
                }

                GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);

                var now = DateTimeOffset.UtcNow;
                int intervalSec = animalTypeCode == "cow" ? 600 : 300;
                foreach (var animal in mine)
                {
                    animal.Hunger = 100;
                    animal.Happiness = (short)Math.Min(100, animal.Happiness + 10);
                    animal.LastFedAt = now.ToString("O");
                    animal.LastProductAt = now.AddSeconds(intervalSec).ToString("O");
                }

                SaveOfflineAnimals();
                AnimalsChanged?.Invoke(Animals);
                HousingFed?.Invoke(animalTypeCode);
                GameEvents.TriggerNotification("Máng ăn", "Đã đổ đầy thức ăn cho cả chuồng.");
                return true;
            }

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

            if (IsOffline)
            {
                EnsureOfflineLoaded();
                var animal = Animals.FirstOrDefault(a => a.AnimalId == animalId);
                if (animal == null) return false;

                var inventory = InventoryController.Instance;
                if (inventory?.Backpack == null ||
                    !inventory.Backpack.RemoveItem("item_animal_feed", 1))
                {
                    GameEvents.TriggerNotification("Chăn nuôi", "Không đủ thức ăn gia súc.");
                    return false;
                }

                GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);

                var now = DateTimeOffset.UtcNow;
                animal.Hunger = 100;
                animal.Happiness = (short)Math.Min(100, animal.Happiness + 10);
                animal.LastFedAt = now.ToString("O");
                animal.LastProductAt = now.AddSeconds(
                    animal.AnimalTypeCode == "cow" ? 600 : 300).ToString("O");

                SaveOfflineAnimals();
                AnimalsChanged?.Invoke(Animals);
                GameEvents.TriggerNotification("Chăn nuôi", $"Đã cho {animal.Name} ăn!");
                return true;
            }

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

            if (IsOffline)
            {
                EnsureOfflineLoaded();
                var animal = Animals.FirstOrDefault(a => a.AnimalId == animalId);
                if (animal == null ||
                    !DateTimeOffset.TryParse(animal.LastProductAt, out var readyAt) ||
                    DateTimeOffset.UtcNow < readyAt)
                {
                    GameEvents.TriggerNotification("Chưa thể thu hoạch",
                        "Hãy cho ăn rồi chờ sản phẩm sẵn sàng.");
                    return false;
                }

                string productCode = animal.AnimalTypeCode == "cow"
                    ? "product_milk"
                    : "product_egg";

                var inventory = InventoryController.Instance;
                if (inventory == null ||
                    !inventory.AddItemToBackpack(productCode, 1, out int remaining) ||
                    remaining > 0)
                {
                    GameEvents.TriggerNotification("Chưa thể thu hoạch", "Túi đồ đã đầy.");
                    return false;
                }

                var now = DateTimeOffset.UtcNow;
                animal.LastProductAt = now.AddSeconds(
                    animal.AnimalTypeCode == "cow" ? 600 : 300).ToString("O");

                SaveOfflineAnimals();
                AnimalsChanged?.Invoke(Animals);
                GameEvents.TriggerNotification("Thu hoạch chuồng trại",
                    $"+1x {productCode}");
                return true;
            }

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
