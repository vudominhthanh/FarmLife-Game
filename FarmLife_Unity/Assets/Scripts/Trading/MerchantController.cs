using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Inventory;
using FarmLife.Progression;
using UnityEngine;
using FarmLife.TimeSystem;

namespace FarmLife.Trading
{
    /// <summary>
    /// Merchant shop controller (Player actively buys/sells with AI-managed dynamic prices).
    /// </summary>
    public class MerchantController : MonoBehaviour
    {
        private readonly List<ShopOffer> defaultOffers = new();
        private TradingService tradingService;
        private InventoryController inventoryController;
        private PlayerLevelController levelController;

        public IReadOnlyList<ShopOffer> Offers => defaultOffers;
        public TradingService Service => tradingService;

        private void Awake()
        {
            tradingService = GetComponent<TradingService>() ?? gameObject.AddComponent<TradingService>();
            SeedDefaultMerchantCatalog();
        }

        public void Bind(InventoryController invCtrl, PlayerLevelController lvlCtrl)
        {
            inventoryController = invCtrl;
            levelController = lvlCtrl;
        }

        private void SeedDefaultMerchantCatalog()
        {
            defaultOffers.Clear();
            var pool = new List<ShopOffer>
            {
                new ShopOffer { OfferId = "offer_wheat", ItemCode = "seed_wheat", DisplayName = "Hạt Lúa Mì", UnitPrice = 20, RequiredLevel = 1, Season = "autumn,winter" },
                new ShopOffer { OfferId = "offer_carrot", ItemCode = "seed_carrot", DisplayName = "Hạt Cà Rốt", UnitPrice = 30, RequiredLevel = 1, Season = "spring,summer" },
                new ShopOffer { OfferId = "offer_tomato", ItemCode = "seed_tomato", DisplayName = "Hạt Cà Chua", UnitPrice = 50, RequiredLevel = 2, Season = "summer,autumn" },
                new ShopOffer { OfferId = "offer_pumpkin", ItemCode = "seed_pumpkin", DisplayName = "Hạt Bí Ngô", UnitPrice = 100, RequiredLevel = 3, Season = "autumn,winter" },
                new ShopOffer { OfferId = "offer_strawberry", ItemCode = "seed_strawberry", DisplayName = "Hạt Dâu Tây", UnitPrice = 80, RequiredLevel = 1, Season = "spring,summer" },
                new ShopOffer { OfferId = "offer_corn", ItemCode = "seed_corn", DisplayName = "Hạt Bắp Ngô", UnitPrice = 60, RequiredLevel = 1, Season = "summer,autumn" },
                new ShopOffer { OfferId = "offer_potato", ItemCode = "seed_potato", DisplayName = "Hạt Khoai Tây", UnitPrice = 45, RequiredLevel = 1, Season = "autumn,winter" }
            };
            string season = TradingService.CurrentSeasonName;
            pool.RemoveAll(o => !string.IsNullOrEmpty(o.Season) && !o.Season.Contains(season));
            long bucket = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 1800L;
            var rng = new System.Random((int)(bucket * 2654435761L));
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            int take = Mathf.Min(4, pool.Count);
            for (int i = 0; i < take; i++)
            {
                var offer = pool[i];
                offer.SellPrice = System.Math.Max(1, offer.UnitPrice / 2);
                offer.StockInitial = 20 + (int)((bucket + i * 7) % 21);
                int sold = PlayerPrefs.GetInt(OfflineStockKey(bucket, offer.ItemCode), 0);
                offer.Stock = Mathf.Max(0, offer.StockInitial - sold);
                defaultOffers.Add(offer);
            }
        }

        private static string OfflineStockKey(long bucket, string itemCode) =>
            $"farmlife_merchant_stock_{bucket}_{itemCode}";

        public long GetDynamicPrice(ShopOffer offer) => offer != null ? offer.UnitPrice : 0;

        public long GetSellPrice(string itemCode, long fallback)
        {
            var offer = defaultOffers.Find(o => o.ItemCode == itemCode);
            return offer != null && offer.SellPrice > 0 ? offer.SellPrice : fallback;
        }

        public async Task RefreshMarketPricesAsync()
        {
            if (tradingService == null) return;
            await tradingService.FetchMarketSnapshotAsync();
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && tradingService.NpcOffers != null)
            {
                defaultOffers.Clear();
                foreach (var o in tradingService.NpcOffers)
                {
                    if (o == null || string.IsNullOrEmpty(o.ItemCode)) continue;
                    defaultOffers.Add(new ShopOffer
                    {
                        OfferId = o.ItemCode,
                        ItemCode = o.ItemCode,
                        DisplayName = string.IsNullOrEmpty(o.ItemName) ? o.ItemCode : o.ItemName,
                        UnitPrice = o.BuyPrice > 0 ? o.BuyPrice : 10,
                        SellPrice = o.SellPrice > 0 ? o.SellPrice : 1,
                        Stock = o.StockRemaining,
                        StockInitial = o.StockInitial,
                        RequiredLevel = 1
                    });
                }
            }
            else if (AuthManager.IsOfflineMode)
            {
                SeedDefaultMerchantCatalog();
            }
        }

        public async Task<bool> BuyOfferAsync(ShopOffer offer, int qty = 1)
        {
            if (offer == null || qty <= 0 || levelController == null || inventoryController == null) return false;

            if (levelController.Profile.Progression.Level < offer.RequiredLevel)
            {
                GameEvents.TriggerNotification("Chưa đủ cấp", $"Cần cấp {offer.RequiredLevel} để mua {offer.DisplayName}!");
                return false;
            }

            if (!offer.IsAvailable || (offer.Stock >= 0 && qty > offer.Stock))
            {
                GameEvents.TriggerNotification("Hết hàng", $"{offer.DisplayName} chỉ còn {Mathf.Max(0, offer.Stock)} trong chuyến này.");
                return false;
            }

            long unitPrice = GetDynamicPrice(offer);
            long totalCost = unitPrice * qty;

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
            {
                var res = !string.IsNullOrEmpty(offer.ListingId)
                    ? await tradingService.BuyListingAsync(offer.ListingId, qty)
                    : null;

                if (res != null)
                {
                    if (!res.IsSuccess)
                    {
                        GameEvents.TriggerNotification("Mua thất bại", res.FriendlyErrorMessage);
                        return false;
                    }
                }
                else
                {
                    var npcRes = await tradingService.NpcBuyAsync(offer.ItemCode, qty);
                    if (!npcRes.IsSuccess)
                    {
                        GameEvents.TriggerNotification("Mua thất bại", npcRes.FriendlyErrorMessage);
                        return false;
                    }
                }

                await Task.WhenAll(levelController.RefreshWalletAsync(), inventoryController.Service.FetchInventoryAsync());

                if (offer.Stock > 0) offer.Stock -= qty;
                await tradingService.FetchMarketSnapshotAsync();

                GameEvents.TriggerNotification("Mua hàng thành công", $"Đã mua {qty}x {offer.DisplayName}!");
                return true;
            }

            if (!levelController.Wallet.CanAfford(totalCost))
            {
                GameEvents.TriggerNotification("Không đủ tiền", $"Cần {totalCost} Coins (hiện có: {levelController.Wallet.TotalCoins}).");
                return false;
            }

            levelController.Wallet.DeductCoins(totalCost);
            long bucket = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 1800L;
            string stockKey = OfflineStockKey(bucket, offer.ItemCode);
            PlayerPrefs.SetInt(stockKey, PlayerPrefs.GetInt(stockKey, 0) + qty);
            PlayerPrefs.Save();
            if (offer.Stock > 0) offer.Stock -= qty;
            inventoryController.AddItemToBackpack(offer.ItemCode, qty, out _);
            GameEvents.TriggerNotification("Mua thành công", $"Đã mua {qty}x {offer.DisplayName} (-{totalCost} Coins).");
            return true;
        }

        public async Task<bool> SellItemFromBackpackAsync(string itemCode, int qty, long unitPrice)
        {
            if (inventoryController == null || inventoryController.Backpack == null || qty <= 0) return false;

            int owned = inventoryController.Backpack.CountTotal(itemCode);
            if (owned < qty)
            {
                GameEvents.TriggerNotification("Không đủ hàng", $"Bạn chỉ có {owned}x {itemCode}.");
                return false;
            }

            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode)
            {
                var res = await tradingService.NpcSellAsync(itemCode, qty);
                if (!res.IsSuccess)
                {
                    GameEvents.TriggerNotification("Bán thất bại", res.FriendlyErrorMessage);
                    return false;
                }
                await Task.WhenAll(levelController.RefreshWalletAsync(), inventoryController.Service.FetchInventoryAsync());
                long got = res.Data != null ? res.Data.TotalPrice : unitPrice * qty;
                GameEvents.TriggerNotification("Bán thành công", $"Đã bán {qty}x {itemCode} (+{got} Coins)!");
                return true;
            }

            inventoryController.Backpack.RemoveItem(itemCode, qty);
            inventoryController.Backpack.NotifyChanged();
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            long earned = unitPrice * qty;
            levelController?.Wallet.AddCoins(earned);
            GameEvents.TriggerNotification("Bán thành công", $"+{earned} Coins!");
            return true;
        }
    }
}
