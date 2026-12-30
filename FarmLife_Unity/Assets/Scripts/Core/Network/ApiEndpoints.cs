namespace FarmLife.Core.Network
{
    /// <summary>
    /// Centralized API endpoint definitions matching all 27 Spring Boot controllers through API Gateway (:8080).
    /// </summary>
    public static class ApiEndpoints
    {
        public const string DefaultBaseUrl = "http://localhost:8080";
        public const string DefaultWsUrl = "ws://localhost:8080/ws-farmlife";

        // 1. Auth & Identity (:8082)
        public const string AuthRegister = "/api/v1/auth/register";
        public const string AuthLogin = "/api/v1/auth/login";
        public const string AuthRefresh = "/api/v1/auth/refresh";
        public const string AuthLogout = "/api/v1/auth/logout";
        public static string PlayerProfile(string playerId) => $"/api/v1/players/{playerId}/profile";
        public static string PlayerAddXp(string playerId, long xp) => $"/api/v1/players/{playerId}/profile/xp?xp={xp}";
        public static string PlayerSettings(string playerId) => $"/api/v1/players/{playerId}/settings";
        public static string PlayerCustomizations(string playerId) => $"/api/v1/players/{playerId}/customizations";
        public static string PlayerStats(string playerId) => $"/api/v1/players/{playerId}/stats";
        public static string PlayerPlaystyle(string playerId) => $"/api/v1/players/{playerId}/playstyle";
        public static string PlayerDevices(string playerId) => $"/api/v1/players/{playerId}/devices";
        public static string PlayerDevice(string playerId, string deviceId) => $"/api/v1/players/{playerId}/devices/{deviceId}";
        public static string PlayerEnergy(string playerId) => $"/api/v1/players/{playerId}/energy";
        public static string PlayerEnergyConsume(string playerId) => $"/api/v1/players/{playerId}/energy/consume";
        public static string PlayerEnergySleep(string playerId) => $"/api/v1/players/{playerId}/energy/sleep";

        // 2. World (:8083)
        public const string CropsCatalog = "/api/v1/farms/catalog/crops";
        public const string RecipesCatalog = "/api/v1/farms/catalog/recipes";
        public const string FarmMe = "/api/v1/farms/me";
        public static string FarmById(string farmId) => $"/api/v1/farms/{farmId}";
        public static string FarmPlots(string farmId) => $"/api/v1/farms/{farmId}/plots";
        public static string PlotTill(string farmId, string plotId) => $"/api/v1/farms/{farmId}/plots/{plotId}/till";
        public static string PlotPlant(string farmId, string plotId) => $"/api/v1/farms/{farmId}/plots/{plotId}/plant";
        public static string PlotWater(string farmId, string plotId) => $"/api/v1/farms/{farmId}/plots/{plotId}/water";
        public static string PlotHarvest(string farmId, string plotId) => $"/api/v1/farms/{farmId}/plots/{plotId}/harvest";
        public static string PlotClear(string farmId, string plotId) => $"/api/v1/farms/{farmId}/plots/{plotId}/clear";
        public static string FarmAnimals(string farmId) => $"/api/v1/farms/{farmId}/animals";
        public static string AnimalFeed(string farmId, string animalId) => $"/api/v1/farms/{farmId}/animals/{animalId}/feed";
        public static string AnimalCollect(string farmId, string animalId) => $"/api/v1/farms/{farmId}/animals/{animalId}/collect";
        public static string FarmCrafts(string farmId) => $"/api/v1/farms/{farmId}/crafts";
        public static string CraftCollect(string farmId, string queueId) => $"/api/v1/farms/{farmId}/crafts/{queueId}/collect";
        public static string FarmObjects(string farmId) => $"/api/v1/farms/{farmId}/objects";
        public static string FarmObject(string farmId, string objectId) => $"/api/v1/farms/{farmId}/objects/{objectId}";
        public static string FarmObjectState(string farmId, string objectId) => $"/api/v1/farms/{farmId}/objects/{objectId}/state";
        public static string FarmObjectDeposit(string farmId, string objectId) => $"/api/v1/farms/{farmId}/objects/{objectId}/deposit";
        public static string FarmObjectWithdraw(string farmId, string objectId) => $"/api/v1/farms/{farmId}/objects/{objectId}/withdraw";
        public const string FarmActionsSync = "/api/v1/farms/actions/sync";

        // 3. Economy (:8084)
        public const string InventoryMe = "/api/v1/inventory/me";
        public const string InventoryCatalog = "/api/v1/inventory/catalog";
        public const string InventoryMove = "/api/v1/inventory/move";
        public const string WalletMe = "/api/v1/wallets/me";
        public const string Mailbox = "/api/v1/mailbox";
        public static string MailboxClaim(string mailId) => $"/api/v1/mailbox/{mailId}/claim";
        public const string MailboxClaimAll = "/api/v1/mailbox/claim-all";
        public static string MarketListings(string itemCode = null, int page = 0, int size = 20)
        {
            string query = $"page={page}&size={size}";
            if (!string.IsNullOrEmpty(itemCode)) query = $"itemCode={itemCode}&{query}";
            return $"/api/v1/market/listings?{query}";
        }
        public const string MarketCreateListing = "/api/v1/market/listings";
        public static string MarketBuyListing(string listingId) => $"/api/v1/market/listings/{listingId}/buy";
        public static string MarketCancelListing(string listingId) => $"/api/v1/market/listings/{listingId}";
        public const string MarketTickers = "/api/v1/market/tickers";
        public static string MarketCandles(string itemCode, int limit = 30) => $"/api/v1/market/candles/{itemCode}?limit={limit}";
        public const string MarketNpcOffers = "/api/v1/market/npc/offers";
        public const string MarketNpcVisitor = "/api/v1/market/npc/visitor";
        public const string MarketNpcBuy = "/api/v1/market/npc/buy";
        public const string MarketNpcSell = "/api/v1/market/npc/sell";
        public const string MarketVillagerOrders = "/api/v1/market/villager-orders";
        public static string MarketVillagerOrderFulfill(string orderId) => $"/api/v1/market/villager-orders/{orderId}/fulfill";
        public const string MarketVillagerOrderBundleFulfill = "/api/v1/market/villager-orders/fulfill-bundle";

        // 4. Social & Quests (:8085)
        public const string QuestsCatalog = "/api/v1/quests";
        public const string QuestsMe = "/api/v1/quests/me";
        public static string QuestClaim(string playerQuestId) => $"/api/v1/quests/{playerQuestId}/claim";
        public const string ChatsSend = "/api/v1/chats";
        public static string ChatsChannel(string channel) => $"/api/v1/chats/{channel}";
        public const string Friends = "/api/v1/friends";
        public const string FriendRequests = "/api/v1/friends/requests";
        public const string FriendSendRequest = "/api/v1/friends/request";
        public static string FriendAccept(string friendId) => $"/api/v1/friends/{friendId}/accept";
        public static string FriendRemove(string friendId) => $"/api/v1/friends/{friendId}";
        public const string GiftsSend = "/api/v1/gifts";
        public const string GiftsIncoming = "/api/v1/gifts/incoming";
        public static string GiftClaim(string giftId) => $"/api/v1/gifts/{giftId}/claim";
        public const string Guilds = "/api/v1/guilds";
        public const string GuildMe = "/api/v1/guilds/me";
        public static string GuildById(string guildId) => $"/api/v1/guilds/{guildId}";
        public static string GuildJoin(string guildId) => $"/api/v1/guilds/{guildId}/join";
        public static string GuildLeave(string guildId) => $"/api/v1/guilds/{guildId}/leave";
        public static string GuildMembers(string guildId) => $"/api/v1/guilds/{guildId}/members";

        // 5. AI (:8088)
        public const string AiGuideAsk = "/api/v1/ai/guide/ask";
        public static string AiNpcTalk(string npcCode) => $"/api/v1/ai/npc/{npcCode}/talk";
        public static string AiNpcGenerateQuest(string npcCode) => $"/api/v1/ai/npc/{npcCode}/generate-quest";
        public const string AiNpcReadyQuests = "/api/v1/ai/npc/ready-quests";

        // 6. Media & Analytics (:8086, :8087)
        public static string MediaDownloadUrl(string assetKey) => $"/api/v1/media/assets/{assetKey}/download-url";
        public const string AnalyticsTrackEvent = "/api/v1/analytics/events";
        public const string AnalyticsTrackBatch = "/api/v1/analytics/events/batch";

        // 7. STOMP WebSocket Destinations (:8081 via Gateway :8080)
        public const string WsQueueInventory = "/user/queue/inventory";
        public const string WsQueueFarm = "/user/queue/farm";
        public const string WsTopicMarket = "/topic/market";
        public static string WsTopicChat(string channel) => $"/topic/chat/{channel}";
    }
}
