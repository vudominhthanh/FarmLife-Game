using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Inventory;
using FarmLife.TimeSystem;
using UnityEngine;

namespace FarmLife.Production
{
    /// <summary>
    /// Coordinates Windmill and processing machine recipes, inputs, outputs, and Backend craft queue.
    /// </summary>
    public class ProductionController : MonoBehaviour
    {
        public static ProductionController Instance { get; private set; }

        private readonly List<RecipeData> availableRecipes = new();
        private readonly List<MachineJob> activeJobs = new();

        private ProductionService service;
        private InventoryController inventoryController;
        private EnergyController energyController;

        public IReadOnlyList<RecipeData> AvailableRecipes => availableRecipes;
        public IReadOnlyList<MachineJob> ActiveJobs => activeJobs;
        public ProductionService Service => service;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            service = GetComponent<ProductionService>() ?? gameObject.AddComponent<ProductionService>();
            SeedDefaultRecipes();
        }

        private void OnEnable() => GameEvents.OnTimeAdvanced += HandleTimeAdvanced;
        private void OnDisable() => GameEvents.OnTimeAdvanced -= HandleTimeAdvanced;

        public void Bind(InventoryController invCtrl, EnergyController energyCtrl)
        {
            inventoryController = invCtrl;
            energyController = energyCtrl;
        }

        public void RegisterRecipe(RecipeData r)
        {
            if (r != null && !availableRecipes.Contains(r)) availableRecipes.Add(r);
        }

        private void SeedDefaultRecipes()
        {
            if (availableRecipes.Count > 0) return;
            availableRecipes.Add(RecipeData.CreateRuntime("recipe_flour", "Bot Mi Tinh Khiet", "crop_wheat", 2, "item_flour", 1, 15));
            availableRecipes.Add(RecipeData.CreateRuntime("recipe_cornmeal", "Bot Ngo Min", "crop_corn", 2, "item_cornmeal", 1, 20));
            availableRecipes.Add(RecipeData.CreateRuntime("recipe_animal_feed", "Thuc An Gia Suc", "crop_wheat", 1, "item_animal_feed", 2, 10));
            availableRecipes.Add(RecipeData.CreateRuntime("recipe_pumpkin_bread", "Banh Mi Bi Ngo", "crop_pumpkin", 1, "item_pumpkin_bread", 1, 30));
        }

        public void SyncFromServer()
        {
            if (service == null) return;
            if (service.ServerRecipes != null && service.ServerRecipes.Count > 0)
            {
                availableRecipes.Clear();
                foreach (var r in service.ServerRecipes)
                {
                    string inCode = "crop_wheat";
                    int inQty = 1;
                    if (r.Ingredients != null)
                    {
                        foreach (var kv in r.Ingredients)
                        {
                            inCode = kv.Key;
                            inQty = kv.Value;
                            break;
                        }
                    }
                    availableRecipes.Add(RecipeData.CreateRuntime(
                        r.RecipeCode, ItemDefinition.GetDefaultVietnameseName(r.OutputItemCode), inCode, inQty, r.OutputItemCode, r.OutputQty, Mathf.Max(1, r.CraftTimeSec)));
                }
            }

            activeJobs.Clear();
            if (service.ServerQueue != null)
            {
                foreach (var q in service.ServerQueue)
                {
                    if (string.Equals(q.Status, "CLAIMED", System.StringComparison.OrdinalIgnoreCase)
                        || string.Equals(q.Status, "FAILED", System.StringComparison.OrdinalIgnoreCase)
                        || string.Equals(q.Status, "CANCELLED", System.StringComparison.OrdinalIgnoreCase))
                        continue;

                    var r = availableRecipes.Find(x => x.RecipeCode == q.RecipeCode)
                            ?? RecipeData.CreateRuntime(q.RecipeCode, q.RecipeCode, "crop_wheat", 1, "item_flour", 1, 15);
                    float remSec = -1f;
                    if (string.Equals(q.Status, "DONE", System.StringComparison.OrdinalIgnoreCase))
                    {
                        remSec = 0f;
                    }
                    else if (System.DateTimeOffset.TryParse(q.FinishesAt, out var fin))
                    {
                        remSec = (float)System.Math.Max(0.0, (fin.ToUniversalTime() - System.DateTimeOffset.UtcNow).TotalSeconds);
                    }
                    activeJobs.Add(new MachineJob(r, Mathf.Max(1, q.Quantity), remSec));
                }
            }
        }

        private void Update()
        {
            if (activeJobs.Count == 0 || inventoryController == null || inventoryController.Service == null) return;
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
            {
                // Keep visual countdown ticking smoothly on client while BE queue handles authority
                for (int i = 0; i < activeJobs.Count; i++)
                {
                    activeJobs[i].AdvanceSeconds(Time.deltaTime);
                }
                return;
            }

            var outContainer = inventoryController.Service.WindmillOutput;
            for (int i = activeJobs.Count - 1; i >= 0; i--)
            {
                var job = activeJobs[i];
                if (job.AdvanceSeconds(Time.deltaTime) || job.IsCompleted)
                {
                    var outDef = inventoryController.Service.GetOrCreateDefinition(job.OutputItemCode, ItemDefinition.GetDefaultVietnameseName(job.OutputItemCode), ItemType.Processed);
                    if (outDef != null && outContainer != null)
                    {
                        outContainer.AddItem(outDef, job.OutputAmount);
                        GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_WINDMILL_OUT);
                        GameEvents.TriggerMachineJobCompleted("windmill_01", job.OutputItemCode, job.OutputAmount);
                        GameEvents.TriggerNotification("Che bien hoan tat", $"Da hoan thanh {job.OutputAmount}x {outDef.DisplayName}!");
                    }
                    activeJobs.RemoveAt(i);
                }
            }
        }

        public async void StartProcessing(RecipeData recipe, int batchQuantity = 1)
        {
            if (recipe == null || inventoryController == null || inventoryController.Service == null) return;
            int qty = Mathf.Max(1, batchQuantity);
            int totalInputNeeded = recipe.InputAmount * qty;

            bool online = AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null && !string.IsNullOrEmpty(service.MachineObjectId);
            var inputContainer = inventoryController.Service.WindmillInput;
            var backpack = inventoryController.Backpack;
            int availableInMachine = inputContainer != null ? inputContainer.CountTotal(recipe.InputItemCode) : 0;
            int availableInBag = backpack != null ? backpack.CountTotal(recipe.InputItemCode) : 0;

            if (availableInMachine + availableInBag < totalInputNeeded)
            {
                GameEvents.TriggerNotification("Thieu nguyen lieu", $"Can {totalInputNeeded}x {ItemDefinition.GetDefaultVietnameseName(recipe.InputItemCode)} de bat dau!");
                return;
            }

            if (energyController != null && !energyController.CanPerformAction(GameConstants.PROCESS_MACHINE_ENERGY_COST))
            {
                GameEvents.TriggerNotification("Het nang luong", "Ban qua met de van hanh coi xay gio!");
                return;
            }

            if (online)
            {
                var res = await service.StartCraftAsync(recipe.RecipeCode, qty);
                if (!res.IsSuccess)
                {
                    GameEvents.TriggerNotification("Khong the che bien", res.FriendlyErrorMessage);
                    return;
                }
                energyController?.TrySpend(GameConstants.PROCESS_MACHINE_ENERGY_COST);
                SyncFromServer();
                await System.Threading.Tasks.Task.Delay(450);
                await inventoryController.Service.FetchInventoryAsync();
                GameEvents.TriggerMachineJobStarted("windmill_01", recipe.RecipeCode);
                GameEvents.TriggerNotification("Coi xay gio dang chay", $"Dang che bien {qty}x {recipe.DisplayName} tren Server...");
                return;
            }

            int remainingToTake = totalInputNeeded;
            if (inputContainer != null && availableInMachine > 0)
            {
                int takeMachine = Mathf.Min(remainingToTake, availableInMachine);
                inputContainer.RemoveItem(recipe.InputItemCode, takeMachine);
                remainingToTake -= takeMachine;
            }
            if (remainingToTake > 0 && backpack != null)
            {
                backpack.RemoveItem(recipe.InputItemCode, remainingToTake);
                backpack.NotifyChanged();
                GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            }
            energyController?.TrySpend(GameConstants.PROCESS_MACHINE_ENERGY_COST);

            activeJobs.Add(new MachineJob(recipe, qty));
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_WINDMILL_IN);
            GameEvents.TriggerMachineJobStarted("windmill_01", recipe.RecipeCode);
            GameEvents.TriggerNotification("Coi xay gio dang chay", $"Dang che bien {qty}x {recipe.DisplayName}...");
        }

        public async void CollectAllOutputs()
        {
            if (inventoryController == null || inventoryController.Service == null) return;

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && service != null)
            {
                await service.LoadMachineAndQueueAsync();
                int collected = 0;
                foreach (var q in service.ServerQueue)
                {
                    bool ready = string.Equals(q.Status, "DONE", System.StringComparison.OrdinalIgnoreCase);
                    if (!ready && string.Equals(q.Status, "IN_PROGRESS", System.StringComparison.OrdinalIgnoreCase)
                        && System.DateTimeOffset.TryParse(q.FinishesAt, out var finishes))
                    {
                        ready = System.DateTimeOffset.UtcNow >= finishes.ToUniversalTime();
                    }

                    if (ready)
                    {
                        var res = await service.CollectCraftAsync(q.QueueId);
                        if (res.IsSuccess) collected++;
                    }
                }
                if (collected > 0)
                {
                    await System.Threading.Tasks.Task.Delay(500);
                    await inventoryController.Service.FetchInventoryAsync();
                    SyncFromServer();
                    GameEvents.TriggerNotification("Nhan thanh pham", $"Da thu hoach {collected} me che bien vao tui do!");
                }
                return;
            }

            var outContainer = inventoryController.Service.WindmillOutput;
            if (outContainer == null) return;

            for (int i = 0; i < outContainer.Capacity; i++)
            {
                var slot = outContainer.GetSlot(i);
                if (slot != null && !slot.IsEmpty)
                {
                    inventoryController.QuickTransfer(GameConstants.CONTAINER_WINDMILL_OUT, i, GameConstants.CONTAINER_BACKPACK);
                }
            }
        }

        private void HandleTimeAdvanced(int min, int h, int d, Season s, int y, WeatherType w)
        {
            // Real-time ticking runs cleanly inside Update() for seconds-precision countdowns
        }
    }
}
