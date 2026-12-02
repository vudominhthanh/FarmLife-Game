using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Inventory;
using FarmLife.Progression;
using UnityEngine;

namespace FarmLife.Trading
{
    /// <summary>
    /// Controller for Villager buy orders (syncs with /api/v1/market/villager-orders in Online mode).
    /// </summary>
    public class VillagerOrderController : MonoBehaviour
    {
        private readonly List<VillagerOrder> orders = new();
        private InventoryController inventoryController;
        private PlayerLevelController levelController;
        private TradingService tradingService;

        public IReadOnlyList<VillagerOrder> Orders => orders;

        private long lastSeededBucket = -1;

        private void Awake()
        {
            tradingService = GetComponent<TradingService>() ?? gameObject.AddComponent<TradingService>();
            SeedOfflineInvoiceForBucket(GetCurrent30MinBucket());
        }

        public void Bind(InventoryController invCtrl, PlayerLevelController lvlCtrl, TradingService tSvc = null)
        {
            inventoryController = invCtrl;
            levelController = lvlCtrl;
            if (tSvc != null) tradingService = tSvc;
        }

        private static long GetCurrent30MinBucket() => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 1800L;

        public void SeedOfflineInvoiceForBucket(long bucket)
        {
            if (lastSeededBucket == bucket && orders.Count > 0) return;
            lastSeededBucket = bucket;
            orders.Clear();

            var pool = new List<(string code, string name, long unitPrice, long xp)>
            {
                ("crop_wheat", "Lua mi vang", 32, 15),
                ("crop_carrot", "Ca rot tuoi", 45, 20),
                ("crop_corn", "Bap ngo ngot", 55, 25),
                ("crop_tomato", "Ca chua chin", 70, 30),
                ("crop_pumpkin", "Bi ngo khong lo", 105, 40),
                ("item_flour", "Bot mi tinh khiet", 95, 35)
            };

            var rng = new System.Random((int)(bucket * 2654435761L));
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            // Random 1 to 5 distinct invoice lines per visit
            int count = rng.Next(1, System.Math.Min(5, pool.Count) + 1);
            for (int i = 0; i < count; i++)
            {
                var p = pool[i];
                int qty = rng.Next(1, 5);
                orders.Add(new VillagerOrder
                {
                    OrderId = System.Guid.NewGuid().ToString("N"),
                    VillagerCode = "npc_mayor_elder",
                    VillagerName = "Truong Lang Elder",
                    RequestedItemCode = p.code,
                    RequestedAmount = qty,
                    RewardCoins = p.unitPrice * qty,
                    RewardXP = p.xp * qty
                });
            }
        }

        private void SeedDefaultOrders() => SeedOfflineInvoiceForBucket(GetCurrent30MinBucket());

        public List<VillagerOrder> GetPendingOrders()
        {
            return orders.FindAll(o => o != null && !o.IsFulfilled && !o.IsDeclined);
        }

        public bool CanFulfillAllPending()
        {
            var pending = GetPendingOrders();
            if (pending.Count == 0 || inventoryController == null || inventoryController.Backpack == null) return false;

            var needed = new Dictionary<string, int>();
            foreach (var o in pending)
            {
                needed[o.RequestedItemCode] = (needed.TryGetValue(o.RequestedItemCode, out int prev) ? prev : 0) + o.RequestedAmount;
            }
            foreach (var kv in needed)
            {
                if (inventoryController.Backpack.CountTotal(kv.Key) < kv.Value) return false;
            }
            return true;
        }

        public async Task<bool> FulfillAllPendingBundleAsync()
        {
            var pending = GetPendingOrders();
            if (pending.Count == 0 || inventoryController == null || inventoryController.Backpack == null) return false;

            if (!CanFulfillAllPending())
            {
                GameEvents.TriggerNotification("Chua du nong san", "Ban can du tat ca vat pham trong hoa don de giao!");
                return false;
            }

            long totalCoins = 0;
            long totalXp = 0;
            var bundleItems = new List<FulfillVillagerOrderRequest>();
            foreach (var o in pending)
            {
                totalCoins += o.RewardCoins;
                totalXp += o.RewardXP;
                bundleItems.Add(new FulfillVillagerOrderRequest { ItemCode = o.RequestedItemCode, Quantity = o.RequestedAmount });
            }

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && tradingService != null)
            {
                var res = await tradingService.FulfillVillagerOrderBundleAsync(System.Guid.NewGuid().ToString(), bundleItems);
                if (!res.IsSuccess)
                {
                    GameEvents.TriggerNotification("Giao hoa don that bai", res.FriendlyErrorMessage);
                    return false;
                }
                foreach (var o in pending) o.IsFulfilled = true;
                await Task.WhenAll(
                    levelController != null ? levelController.RefreshWalletAsync() : Task.CompletedTask,
                    inventoryController.Service != null ? inventoryController.Service.FetchInventoryAsync() : Task.CompletedTask
                );
                if (totalXp > 0) levelController?.AddXp(totalXp);
                long serverCoins = res.Data != null ? res.Data.TotalPrice : totalCoins;
                GameEvents.TriggerNotification("Giao hoa don thanh cong!", $"Nhan +{serverCoins} Coins & +{totalXp} XP!");
                return true;
            }

            foreach (var o in pending)
            {
                inventoryController.Backpack.RemoveItem(o.RequestedItemCode, o.RequestedAmount);
                o.IsFulfilled = true;
            }
            inventoryController.Backpack.NotifyChanged();
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);

            levelController?.Wallet.AddCoins(totalCoins);
            if (totalXp > 0) levelController?.AddXp(totalXp);
            GameEvents.TriggerNotification("Giao hoa don thanh cong!", $"Nhan +{totalCoins} Coins & +{totalXp} XP!");
            return true;
        }

        public void DeclineAllPending()
        {
            foreach (var o in orders)
            {
                if (o != null && !o.IsFulfilled) o.IsDeclined = true;
            }
            GameEvents.TriggerNotification("Da tu choi hoa don", "Dan lang se quay lai voi hoa don moi vao luot sau.");
        }

        public async Task RefreshOrdersAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || tradingService == null) return;
            var serverOrders = await tradingService.FetchVillagerOrdersAsync();
            if (serverOrders != null && serverOrders.Count > 0)
            {
                orders.Clear();
                foreach (var s in serverOrders)
                {
                    orders.Add(new VillagerOrder
                    {
                        OrderId = s.OrderId,
                        VillagerCode = s.NpcCode,
                        VillagerName = s.VillagerName,
                        RequestedItemCode = s.ItemCode,
                        RequestedAmount = s.Quantity,
                        RewardCoins = s.TotalPrice,
                        RewardXP = 25
                    });
                }
            }
        }

        public VillagerOrder GetFirstPendingOrder()
        {
            return orders.Find(o => !o.IsFulfilled && !o.IsDeclined);
        }

        public async Task<bool> FulfillOrderAsync(VillagerOrder order)
        {
            if (order == null || order.IsFulfilled || inventoryController == null || inventoryController.Backpack == null) return false;

            int count = inventoryController.Backpack.CountTotal(order.RequestedItemCode);
            if (count < order.RequestedAmount)
            {
                GameEvents.TriggerNotification("Chưa đủ nông sản", $"Cần {order.RequestedAmount}x {order.RequestedItemCode} (hiện có: {count}).");
                return false;
            }

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && tradingService != null)
            {
                var res = await tradingService.FulfillVillagerOrderAsync(order.OrderId, order.RequestedItemCode, order.RequestedAmount);
                if (!res.IsSuccess)
                {
                    GameEvents.TriggerNotification("Giao hàng thất bại", res.FriendlyErrorMessage);
                    return false;
                }
                order.IsFulfilled = true;
                await Task.WhenAll(
                    levelController != null ? levelController.RefreshWalletAsync() : Task.CompletedTask,
                    inventoryController.Service != null ? inventoryController.Service.FetchInventoryAsync() : Task.CompletedTask
                );
                long coins = res.Data != null ? res.Data.TotalPrice : order.RewardCoins;
                GameEvents.TriggerNotification("Giao hàng thành công!", $"{order.VillagerName} rất hài lòng! +{coins} Coins.");
                return true;
            }

            inventoryController.Backpack.RemoveItem(order.RequestedItemCode, order.RequestedAmount);
            inventoryController.Backpack.NotifyChanged();
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);

            order.IsFulfilled = true;
            levelController?.Wallet.AddCoins(order.RewardCoins);
            levelController?.AddXp(order.RewardXP);
            GameEvents.TriggerNotification("Giao hàng thành công!", $"{order.VillagerName} rất vui! +{order.RewardCoins} Coins, +{order.RewardXP} XP.");
            return true;
        }

        public void DeclineOrder(VillagerOrder order)
        {
            if (order == null) return;
            order.IsDeclined = true;
            GameEvents.TriggerNotification("Đã từ chối đơn", $"Bạn đã từ chối yêu cầu của {order.VillagerName}.");
        }
    }
}
