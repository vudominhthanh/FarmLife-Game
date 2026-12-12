using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;
using FarmLife.TimeSystem;

namespace FarmLife.Trading
{
    /// <summary>
    /// Handles Market APIs (/api/v1/market/listings, /buy, /tickers, /candles) and Q-Learning AI prices.
    /// </summary>
    public class TradingService : MonoBehaviour
    {
        public List<MarketListingResponse> ActiveListings { get; private set; } = new();
        public List<MarketTickerResponse> Tickers { get; private set; } = new();
        public List<PriceCandleResponse> SelectedCandles { get; private set; } = new();
        public List<NpcShopOfferDto> NpcOffers { get; private set; } = new();
        public List<VillagerOrderDto> VillagerOrders { get; private set; } = new();

        public static string CurrentSeasonName =>
            TimeController.Instance != null
                ? TimeController.Instance.CurrentSeason.ToString().ToLowerInvariant()
                : "spring";

        public void RegisterRealtimeHandlers()
        {
            if (StompClient.Instance != null)
            {
                StompClient.Instance.Subscribe(ApiEndpoints.WsTopicMarket, msg => { _ = FetchMarketSnapshotAsync(); });
            }
        }

        public async Task FetchMarketSnapshotAsync(string itemCodeFilter = null)
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;

            var listingsTask = ApiClient.Instance.GetAsync<PageResponse<MarketListingResponse>>(ApiEndpoints.MarketListings(itemCodeFilter));
            var tickersTask = ApiClient.Instance.GetAsync<List<MarketTickerResponse>>(ApiEndpoints.MarketTickers);
            var offersTask = ApiClient.Instance.GetAsync<List<NpcShopOfferDto>>(ApiEndpoints.MarketNpcOffers + "?season=" + CurrentSeasonName);
            await Task.WhenAll(listingsTask, tickersTask, offersTask);

            if (listingsTask.Result.IsSuccess && listingsTask.Result.Data?.Content != null)
            {
                ActiveListings = listingsTask.Result.Data.Content;
            }
            if (tickersTask.Result.IsSuccess && tickersTask.Result.Data != null)
            {
                Tickers = tickersTask.Result.Data;
            }
            if (offersTask.Result.IsSuccess && offersTask.Result.Data != null)
            {
                NpcOffers = offersTask.Result.Data;
            }
            GameEvents.TriggerMarketUpdated();
        }

        public async Task<NpcVisitorDto> FetchCurrentNpcVisitorAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return null;
            var res = await ApiClient.Instance.GetAsync<NpcVisitorDto>(ApiEndpoints.MarketNpcVisitor);
            return res.IsSuccess ? res.Data : null;
        }

        public async Task<List<VillagerOrderDto>> FetchVillagerOrdersAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return VillagerOrders;
            var res = await ApiClient.Instance.GetAsync<List<VillagerOrderDto>>(ApiEndpoints.MarketVillagerOrders);
            if (res.IsSuccess && res.Data != null)
            {
                VillagerOrders = res.Data;
                GameEvents.TriggerMarketUpdated();
            }
            return VillagerOrders;
        }

        public async Task<ApiResult<NpcTradeResponse>> NpcBuyAsync(string itemCode, int qty)
        {
            if (ApiClient.Instance == null) return ApiResult<NpcTradeResponse>.Fail(0, null, "No ApiClient", true);
            var req = new NpcTradeRequest { ItemCode = itemCode, Quantity = qty, Season = CurrentSeasonName };
            var res = await ApiClient.Instance.PostAsync<NpcTradeRequest, NpcTradeResponse>(ApiEndpoints.MarketNpcBuy, req);
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }

        public async Task<ApiResult<NpcTradeResponse>> NpcSellAsync(string itemCode, int qty)
        {
            if (ApiClient.Instance == null) return ApiResult<NpcTradeResponse>.Fail(0, null, "No ApiClient", true);
            var req = new NpcTradeRequest { ItemCode = itemCode, Quantity = qty };
            var res = await ApiClient.Instance.PostAsync<NpcTradeRequest, NpcTradeResponse>(ApiEndpoints.MarketNpcSell, req);
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }

        public async Task<ApiResult<NpcTradeResponse>> FulfillVillagerOrderAsync(string orderId, string itemCode, int qty)
        {
            if (ApiClient.Instance == null) return ApiResult<NpcTradeResponse>.Fail(0, null, "No ApiClient", true);
            var req = new FulfillVillagerOrderRequest { ItemCode = itemCode, Quantity = qty };
            var res = await ApiClient.Instance.PostAsync<FulfillVillagerOrderRequest, NpcTradeResponse>(ApiEndpoints.MarketVillagerOrderFulfill(orderId), req);
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }

        public async Task<ApiResult<NpcTradeResponse>> FulfillVillagerOrderBundleAsync(string bundleId, List<FulfillVillagerOrderRequest> items)
        {
            if (ApiClient.Instance == null) return ApiResult<NpcTradeResponse>.Fail(0, null, "No ApiClient", true);
            var req = new FulfillVillagerBundleRequest { BundleId = bundleId, Items = items ?? new List<FulfillVillagerOrderRequest>() };
            var res = await ApiClient.Instance.PostAsync<FulfillVillagerBundleRequest, NpcTradeResponse>(ApiEndpoints.MarketVillagerOrderBundleFulfill, req);
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }

        public async Task FetchCandlesAsync(string itemCode, int limit = 30)
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;
            var res = await ApiClient.Instance.GetAsync<List<PriceCandleResponse>>(ApiEndpoints.MarketCandles(itemCode, limit));
            if (res.IsSuccess && res.Data != null)
            {
                SelectedCandles = res.Data;
                GameEvents.TriggerMarketUpdated();
            }
        }

        public long GetAiPriceForItem(string itemCode, long fallbackPrice)
        {
            var ticker = Tickers.Find(t => string.Equals(t.ItemCode, itemCode, StringComparison.OrdinalIgnoreCase));
            return ticker != null && ticker.CurrentPrice > 0 ? ticker.CurrentPrice : fallbackPrice;
        }

        public async Task<ApiResult<MarketListingResponse>> CreateSellListingAsync(string itemCode, int qty, long unitPrice)
        {
            if (ApiClient.Instance == null) return ApiResult<MarketListingResponse>.Fail(0, null, "No ApiClient", true);
            var req = new MarketListingRequest { ItemCode = itemCode, Quantity = qty, UnitPrice = unitPrice };
            var res = await ApiClient.Instance.PostAsync<MarketListingRequest, MarketListingResponse>(ApiEndpoints.MarketCreateListing, req);
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }

        public async Task<ApiResult<MarketOrderResponse>> BuyListingAsync(string listingId, int qty)
        {
            if (ApiClient.Instance == null) return ApiResult<MarketOrderResponse>.Fail(0, null, "No ApiClient", true);
            var req = new BuyOrderRequest { Quantity = qty };
            var res = await ApiClient.Instance.PostAsync<BuyOrderRequest, MarketOrderResponse>(ApiEndpoints.MarketBuyListing(listingId), req);
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }

        public async Task<ApiResult<bool>> CancelListingAsync(string listingId)
        {
            if (ApiClient.Instance == null) return ApiResult<bool>.Fail(0, null, "No ApiClient", true);
            var res = await ApiClient.Instance.DeleteAsync(ApiEndpoints.MarketCancelListing(listingId));
            if (res.IsSuccess) await FetchMarketSnapshotAsync();
            return res;
        }
    }
}
