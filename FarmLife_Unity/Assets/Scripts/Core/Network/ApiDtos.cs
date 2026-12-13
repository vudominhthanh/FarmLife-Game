using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FarmLife.Core.Network
{
    // ================= COMMON ERROR & PAGINATION =================

    public class ApiErrorResponse
    {
        [JsonProperty("timestamp")] public string Timestamp;
        [JsonProperty("status")] public int Status;
        [JsonProperty("errorCode")] public string ErrorCode;
        [JsonProperty("message")] public string Message;
        [JsonProperty("path")] public string Path;
        [JsonProperty("fieldErrors")] public Dictionary<string, string> FieldErrors;
    }

    public class PageResponse<T>
    {
        [JsonProperty("content")] public List<T> Content = new();
        [JsonProperty("totalElements")] public long TotalElements;
        [JsonProperty("totalPages")] public int TotalPages;
        [JsonProperty("number")] public int Number;
        [JsonProperty("size")] public int Size;
    }

    // ================= AUTH & IDENTITY =================

    public class LoginRequest
    {
        [JsonProperty("usernameOrEmail")] public string UsernameOrEmail;
        [JsonProperty("password")] public string Password;
        [JsonProperty("deviceId")] public string DeviceId;
        [JsonProperty("platform")] public string Platform;
    }

    public class RegisterRequest
    {
        [JsonProperty("username")] public string Username;
        [JsonProperty("email")] public string Email;
        [JsonProperty("password")] public string Password;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("region")] public string Region = "sea";
        [JsonProperty("language")] public string Language = "vi";
        [JsonProperty("deviceId")] public string DeviceId;
        [JsonProperty("platform")] public string Platform;
    }

    public class AuthResponse
    {
        [JsonProperty("accessToken")] public string AccessToken;
        [JsonProperty("refreshToken")] public string RefreshToken;
        [JsonProperty("tokenType")] public string TokenType;
        [JsonProperty("expiresAt")] public string ExpiresAt;
        [JsonProperty("player")] public PlayerSummary Player;
    }

    public class PlayerSummary
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("accountId")] public string AccountId;
        [JsonProperty("username")] public string Username;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("region")] public string Region;
        [JsonProperty("language")] public string Language;
        [JsonProperty("level")] public int Level;
        [JsonProperty("xp")] public long Xp;
        [JsonProperty("avatarCode")] public string AvatarCode;
        [JsonProperty("playStyleTag")] public string PlayStyleTag;
    }

    public class PlayerProfileResponse
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("level")] public int Level;
        [JsonProperty("xp")] public long Xp;
        [JsonProperty("titleCode")] public string TitleCode;
        [JsonProperty("bio")] public string Bio;
        [JsonProperty("version")] public long Version;
        [JsonProperty("updatedAt")] public string UpdatedAt;
    }

    public class UpdateProfileRequest
    {
        [JsonProperty("titleCode")] public string TitleCode;
        [JsonProperty("bio")] public string Bio;
    }

    public class PlayerSettingsResponse
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("language")] public string Language;
        [JsonProperty("musicVolume")] public short MusicVolume;
        [JsonProperty("sfxVolume")] public short SfxVolume;
        [JsonProperty("notifications")] public JObject Notifications;
        [JsonProperty("privacy")] public JObject Privacy;
        [JsonProperty("version")] public long Version;
    }

    public class UpdateSettingsRequest
    {
        [JsonProperty("language")] public string Language;
        [JsonProperty("musicVolume")] public short MusicVolume;
        [JsonProperty("sfxVolume")] public short SfxVolume;
        [JsonProperty("notifications")] public JObject Notifications;
        [JsonProperty("privacy")] public JObject Privacy;
    }

    public class CustomizationResponse
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("avatarCode")] public string AvatarCode;
        [JsonProperty("customAvatarAssetKey")] public string CustomAvatarAssetKey;
        [JsonProperty("frameCode")] public string FrameCode;
        [JsonProperty("farmThemeCode")] public string FarmThemeCode;
        [JsonProperty("uiPalette")] public string UiPalette;
        [JsonProperty("petCompanionCode")] public string PetCompanionCode;
    }

    public class UpdateCustomizationRequest
    {
        [JsonProperty("avatarCode")] public string AvatarCode;
        [JsonProperty("frameCode")] public string FrameCode;
        [JsonProperty("farmThemeCode")] public string FarmThemeCode;
        [JsonProperty("uiPalette")] public string UiPalette;
        [JsonProperty("petCompanionCode")] public string PetCompanionCode;
    }

    // ================= WORLD & FARMING =================

    public class FarmResponse
    {
        [JsonProperty("farmId")] public string FarmId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("sizeLevel")] public int SizeLevel;
        [JsonProperty("gridWidth")] public short GridWidth;
        [JsonProperty("gridHeight")] public short GridHeight;
        [JsonProperty("weather")] public string Weather;
        [JsonProperty("season")] public string Season;
        [JsonProperty("version")] public long Version;
    }

    public class PlotResponse
    {
        [JsonProperty("plotId")] public string PlotId;
        [JsonProperty("farmId")] public string FarmId;
        [JsonProperty("coordX")] public short CoordX;
        [JsonProperty("coordY")] public short CoordY;
        [JsonProperty("soilQuality")] public short SoilQuality;
        [JsonProperty("terrainType")] public string TerrainType;
        [JsonProperty("locked")] public bool Locked;
        [JsonProperty("soilState")] public string SoilState;
        [JsonProperty("lastWateredAt")] public string LastWateredAt;
        [JsonProperty("activePlanting")] public ActivePlantingResponse ActivePlanting;
    }

    public class ActivePlantingResponse
    {
        [JsonProperty("plotId")] public string PlotId;
        [JsonProperty("cropCode")] public string CropCode;
        [JsonProperty("currentStage")] public short CurrentStage;
        [JsonProperty("plantedAt")] public string PlantedAt;
        [JsonProperty("nextStageAt")] public string NextStageAt;
        [JsonProperty("readyAt")] public string ReadyAt;
        [JsonProperty("watered")] public bool Watered;
        [JsonProperty("harvestCount")] public short HarvestCount;
        [JsonProperty("withered")] public bool Withered;
        [JsonProperty("status")] public string Status;
        [JsonProperty("version")] public long Version;
    }

    public class PlantCropRequest
    {
        [JsonProperty("cropCode")] public string CropCode;
    }

    public class HarvestResponse
    {
        [JsonProperty("plotId")] public string PlotId;
        [JsonProperty("harvestItemCode")] public string HarvestItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("quality")] public short Quality;
        [JsonProperty("expGained")] public int ExpGained;
    }

    public class CraftRequest
    {
        [JsonProperty("machineObjectId")] public string MachineObjectId;
        [JsonProperty("recipeCode")] public string RecipeCode;
        [JsonProperty("quantity")] public int Quantity = 1;
    }

    public class CraftQueueResponse
    {
        [JsonProperty("queueId")] public string QueueId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("machineObjectId")] public string MachineObjectId;
        [JsonProperty("recipeCode")] public string RecipeCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("status")] public string Status;
        [JsonProperty("startedAt")] public string StartedAt;
        [JsonProperty("finishesAt")] public string FinishesAt;
    }

    public class PlacedObjectResponse
    {
        [JsonProperty("objectId")] public string ObjectId;
        [JsonProperty("farmId")] public string FarmId;
        [JsonProperty("objectCode")] public string ObjectCode;
        [JsonProperty("objectType")] public string ObjectType;
        [JsonProperty("originX")] public int OriginX;
        [JsonProperty("originY")] public int OriginY;
        [JsonProperty("maxCapacity")] public int? MaxCapacity;
        [JsonProperty("stateMetadata")] public Dictionary<string, object> StateMetadata;
    }

    public class AnimalResponse
    {
        [JsonProperty("animalId")] public string AnimalId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("housingObjectId")] public string HousingObjectId;
        [JsonProperty("animalTypeCode")] public string AnimalTypeCode;
        [JsonProperty("name")] public string Name;
        [JsonProperty("ageSec")] public long AgeSec;
        [JsonProperty("hunger")] public short Hunger;
        [JsonProperty("happiness")] public short Happiness;
        [JsonProperty("stage")] public string Stage;
        [JsonProperty("lastFedAt")] public string LastFedAt;
        [JsonProperty("lastProductAt")] public string LastProductAt;
    }

    public class CollectProductResponse
    {
        [JsonProperty("animalId")] public string AnimalId;
        [JsonProperty("productItemCode")] public string ProductItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("expGained")] public int ExpGained;
    }

    public class ReplayActionDto
    {
        [JsonProperty("clientSeq")] public long ClientSeq;
        [JsonProperty("actionType")] public string ActionType;
        [JsonProperty("idempotencyKey")] public string IdempotencyKey;
        [JsonProperty("payload")] public Dictionary<string, object> Payload;
    }

    public class SyncReplayRequest
    {
        [JsonProperty("actions")] public List<ReplayActionDto> Actions = new();
    }

    public class SyncReplayResponse
    {
        [JsonProperty("acceptedCount")] public int AcceptedCount;
        [JsonProperty("rejectedCount")] public int RejectedCount;
    }

    // ================= ECONOMY, INVENTORY, WALLET, MARKET, MAILBOX =================

    public class InventoryResponse
    {
        [JsonProperty("inventoryId")] public string InventoryId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("capacity")] public int Capacity;
        [JsonProperty("unclaimedMailboxCount")] public long UnclaimedMailboxCount;
        [JsonProperty("slots")] public List<InventorySlotDto> Slots = new();
    }

    public class InventorySlotDto
    {
        [JsonProperty("slotId")] public string SlotId;
        [JsonProperty("slotIndex")] public short SlotIndex;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("itemName")] public string ItemName;
        [JsonProperty("category")] public string Category;
        [JsonProperty("rarity")] public string Rarity;
        [JsonProperty("iconAssetKey")] public string IconAssetKey;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("lockedQuantity")] public int LockedQuantity;
        [JsonProperty("maxStack")] public int MaxStack;
        [JsonProperty("quality")] public short Quality;
    }

    public class WalletBalanceResponse
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("gold")] public long Gold;
        [JsonProperty("gems")] public long Gems;
        [JsonProperty("version")] public long Version;
    }

    public class MailboxItemResponse
    {
        [JsonProperty("mailItemId")] public string MailItemId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("quality")] public int Quality;
        [JsonProperty("sourceType")] public string SourceType;
        [JsonProperty("expiresAt")] public string ExpiresAt;
        [JsonProperty("createdAt")] public string CreatedAt;
    }

    public class ClaimMailboxResponse
    {
        [JsonProperty("mailItemId")] public string MailItemId;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("success")] public bool Success;
        [JsonProperty("message")] public string Message;
    }

    public class MarketListingRequest
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("unitPrice")] public long UnitPrice;
    }

    public class MarketListingResponse
    {
        [JsonProperty("listingId")] public string ListingId;
        [JsonProperty("sellerId")] public string SellerId;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("initialQuantity")] public int InitialQuantity;
        [JsonProperty("remainingQuantity")] public int RemainingQuantity;
        [JsonProperty("unitPrice")] public long UnitPrice;
        [JsonProperty("status")] public string Status;
        [JsonProperty("expiresAt")] public string ExpiresAt;
    }

    public class BuyOrderRequest
    {
        [JsonProperty("quantity")] public int Quantity;
    }

    public class MarketOrderResponse
    {
        [JsonProperty("orderId")] public string OrderId;
        [JsonProperty("listingId")] public string ListingId;
        [JsonProperty("buyerId")] public string BuyerId;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("unitPrice")] public long UnitPrice;
        [JsonProperty("totalPrice")] public long TotalPrice;
        [JsonProperty("tax")] public long Tax;
        [JsonProperty("status")] public string Status;
    }

    public class MarketTickerResponse
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("basePrice")] public long BasePrice;
        [JsonProperty("minPrice")] public long MinPrice;
        [JsonProperty("maxPrice")] public long MaxPrice;
        [JsonProperty("currentPrice")] public long CurrentPrice;
        [JsonProperty("supplyVolume24h")] public long SupplyVolume24h;
        [JsonProperty("demandVolume24h")] public long DemandVolume24h;
        [JsonProperty("volatilityFactor")] public decimal VolatilityFactor;
        [JsonProperty("updatedAt")] public string UpdatedAt;
        [JsonProperty("trend")] public string Trend;
        [JsonProperty("lastPercentChange")] public double LastPercentChange;
    }

    public class PriceCandleResponse
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("bucketTime")] public string BucketTime;
        [JsonProperty("open")] public long Open;
        [JsonProperty("high")] public long High;
        [JsonProperty("low")] public long Low;
        [JsonProperty("close")] public long Close;
        [JsonProperty("volume")] public long Volume;
    }

    // ================= SOCIAL & QUESTS =================

    public class QuestResponse
    {
        [JsonProperty("questCode")] public string QuestCode;
        [JsonProperty("title")] public string Title;
        [JsonProperty("description")] public string Description;
        [JsonProperty("type")] public string Type;
        [JsonProperty("goalType")] public string GoalType;
        [JsonProperty("goalTarget")] public int GoalTarget;
        [JsonProperty("rewardJson")] public Dictionary<string, object> RewardJson;
        [JsonProperty("isPersonalized")] public bool IsPersonalized;
        [JsonProperty("source")] public string Source;
        [JsonProperty("sourceNpcCode")] public string SourceNpcCode;
        [JsonProperty("isActive")] public bool IsActive;
    }

    public class PlayerQuestResponse
    {
        [JsonProperty("playerQuestId")] public string PlayerQuestId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("questCode")] public string QuestCode;
        [JsonProperty("progress")] public int Progress;
        [JsonProperty("status")] public string Status;
        [JsonProperty("assignedAt")] public string AssignedAt;
        [JsonProperty("completedAt")] public string CompletedAt;
        [JsonProperty("claimedAt")] public string ClaimedAt;
    }

    public class ClaimQuestRewardResponse
    {
        [JsonProperty("playerQuestId")] public string PlayerQuestId;
        [JsonProperty("questCode")] public string QuestCode;
        [JsonProperty("rewardClaimed")] public Dictionary<string, object> RewardClaimed;
        [JsonProperty("success")] public bool Success;
        [JsonProperty("message")] public string Message;
    }

    public class SendChatMessageRequest
    {
        [JsonProperty("channel")] public string Channel;
        [JsonProperty("content")] public string Content;
    }

    public class ChatMessageResponse
    {
        [JsonProperty("msgId")] public long MsgId;
        [JsonProperty("sentAt")] public string SentAt;
        [JsonProperty("channel")] public string Channel;
        [JsonProperty("senderId")] public string SenderId;
        [JsonProperty("content")] public string Content;
    }

    public class FriendRequestDto
    {
        [JsonProperty("targetPlayerId")] public string TargetPlayerId;
    }

    public class FriendResponse
    {
        [JsonProperty("friendPlayerId")] public string FriendPlayerId;
        [JsonProperty("status")] public string Status;
        [JsonProperty("requestedBy")] public string RequestedBy;
        [JsonProperty("createdAt")] public string CreatedAt;
    }

    public class SendGiftRequest
    {
        [JsonProperty("receiverId")] public string ReceiverId;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("message")] public string Message;
    }

    public class GiftResponse
    {
        [JsonProperty("giftId")] public string GiftId;
        [JsonProperty("senderId")] public string SenderId;
        [JsonProperty("receiverId")] public string ReceiverId;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("message")] public string Message;
        [JsonProperty("claimed")] public bool Claimed;
    }

    public class GuildCreateRequest
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description;
        [JsonProperty("bannerAssetKey")] public string BannerAssetKey;
    }

    public class GuildResponse
    {
        [JsonProperty("guildId")] public string GuildId;
        [JsonProperty("name")] public string Name;
        [JsonProperty("leaderId")] public string LeaderId;
        [JsonProperty("level")] public int Level;
        [JsonProperty("maxMembers")] public int MaxMembers;
        [JsonProperty("description")] public string Description;
        [JsonProperty("currentMemberCount")] public long CurrentMemberCount;
    }

    public class GuildMemberResponse
    {
        [JsonProperty("guildId")] public string GuildId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("role")] public string Role;
        [JsonProperty("joinedAt")] public string JoinedAt;
    }

    // ================= AI SERVICE =================

    public class AskGuideRequest
    {
        [JsonProperty("question")] public string Question;
        [JsonProperty("category")] public string Category;
    }

    public class AskGuideResponse
    {
        [JsonProperty("question")] public string Question;
        [JsonProperty("answer")] public string Answer;
        [JsonProperty("citedChunkTitles")] public List<string> CitedChunkTitles = new();
    }

    public class NpcTalkRequest
    {
        [JsonProperty("message")] public string Message;
    }

    public class NpcTalkResponse
    {
        [JsonProperty("npcCode")] public string NpcCode;
        [JsonProperty("npcName")] public string NpcName;
        [JsonProperty("reply")] public string Reply;
        [JsonProperty("fsmState")] public string FsmState;
        [JsonProperty("affectionScore")] public int? AffectionScore;
        [JsonProperty("relationship")] public string Relationship;
    }

    public class GenerateQuestRequest
    {
        [JsonProperty("npcCode")] public string NpcCode;
        [JsonProperty("context")] public string Context;
    }

    public class PregeneratedQuestResponse
    {
        [JsonProperty("pregenId")] public string PregenId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("npcCode")] public string NpcCode;
        [JsonProperty("ruleId")] public int? RuleId;
        [JsonProperty("questPayload")] public Dictionary<string, object> QuestPayload;
        [JsonProperty("dialogueText")] public string DialogueText;
        [JsonProperty("status")] public string Status;
        [JsonProperty("expiresAt")] public string ExpiresAt;
    }

    // ================= REALTIME WEBSOCKET EVENTS =================

    public class ReservationResolvedEventDto
    {
        [JsonProperty("reservationId")] public string ReservationId;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("reason")] public string Reason;
        [JsonProperty("refId")] public string RefId;
        [JsonProperty("success")] public bool Success;
        [JsonProperty("failureReason")] public string FailureReason;
    }

    public class InventorySlotDeltaDto
    {
        [JsonProperty("slotId")] public string SlotId;
        [JsonProperty("slotIndex")] public int SlotIndex;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("delta")] public int Delta;
        [JsonProperty("newQuantity")] public int NewQuantity;
    }

    public class InventoryUpdatedEventDto
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("inventoryId")] public string InventoryId;
        [JsonProperty("reason")] public string Reason;
        [JsonProperty("refId")] public string RefId;
        [JsonProperty("slots")] public List<InventorySlotDeltaDto> Slots = new();
        [JsonProperty("overflowToMailbox")] public bool OverflowToMailbox;
    }

    // ================= MINIMALIST HOME / CATALOG / NPC TRADE DTOs =================

    public class RefreshTokenRequest
    {
        [JsonProperty("refreshToken")] public string RefreshToken;
    }

    public class CropCatalogDto
    {
        [JsonProperty("cropCode")] public string CropCode;
        [JsonProperty("seedItemCode")] public string SeedItemCode;
        [JsonProperty("harvestItemCode")] public string HarvestItemCode;
        [JsonProperty("name")] public string Name;
        [JsonProperty("stageDurations")] public List<int> StageDurations = new();
        [JsonProperty("regrowSec")] public int? RegrowSec;
        [JsonProperty("minYield")] public int MinYield;
        [JsonProperty("maxYield")] public int MaxYield;
        [JsonProperty("allowedSeasons")] public List<string> AllowedSeasons = new();
        [JsonProperty("spriteAssetKeys")] public List<string> SpriteAssetKeys = new();
    }

    public class RecipeCatalogDto
    {
        [JsonProperty("recipeCode")] public string RecipeCode;
        [JsonProperty("outputItemCode")] public string OutputItemCode;
        [JsonProperty("outputQty")] public int OutputQty;
        [JsonProperty("craftTimeSec")] public int CraftTimeSec;
        [JsonProperty("requiredLevel")] public int RequiredLevel;
        [JsonProperty("ingredients")] public Dictionary<string, int> Ingredients = new();
        [JsonProperty("machineType")] public string MachineType;
        [JsonProperty("iconAssetKey")] public string IconAssetKey;
    }

    public class ContainerTransferRequest
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("quality")] public short Quality = 100;
        [JsonProperty("slotIndex")] public int? SlotIndex;
    }

    public class ContainerStateRequest
    {
        [JsonProperty("stateMetadata")] public Dictionary<string, object> StateMetadata = new();
    }

    public class MoveSlotRequest
    {
        [JsonProperty("fromSlotIndex")] public int FromSlotIndex;
        [JsonProperty("toSlotIndex")] public int ToSlotIndex;
        [JsonProperty("quantity")] public int? Quantity;
    }

    public class ItemCatalogDto
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("name")] public string Name;
        [JsonProperty("category")] public string Category;
        [JsonProperty("stackable")] public bool Stackable;
        [JsonProperty("maxStack")] public int MaxStack;
        [JsonProperty("baseValue")] public long BaseValue;
        [JsonProperty("rarity")] public string Rarity;
        [JsonProperty("iconAssetKey")] public string IconAssetKey;
        [JsonProperty("isTradable")] public bool IsTradable;
    }

    public class NpcShopOfferDto
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("itemName")] public string ItemName;
        [JsonProperty("category")] public string Category;
        [JsonProperty("buyPrice")] public long BuyPrice;
        [JsonProperty("sellPrice")] public long SellPrice;
        [JsonProperty("basePrice")] public long BasePrice;
        [JsonProperty("trend")] public string Trend;
        [JsonProperty("iconAssetKey")] public string IconAssetKey;
        [JsonProperty("stockRemaining")] public int StockRemaining;
        [JsonProperty("stockInitial")] public int StockInitial;
    }

    public class NpcTradeRequest
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity = 1;
        [JsonProperty("season")] public string Season;
    }

    public class NpcTradeResponse
    {
        [JsonProperty("action")] public string Action;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("unitPrice")] public long UnitPrice;
        [JsonProperty("totalPrice")] public long TotalPrice;
        [JsonProperty("balanceAfter")] public long BalanceAfter;
    }

    public class VillagerOrderDto
    {
        [JsonProperty("orderId")] public string OrderId;
        [JsonProperty("villagerName")] public string VillagerName;
        [JsonProperty("npcCode")] public string NpcCode;
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("itemName")] public string ItemName;
        [JsonProperty("quantity")] public int Quantity;
        [JsonProperty("unitPrice")] public long UnitPrice;
        [JsonProperty("totalPrice")] public long TotalPrice;
        [JsonProperty("dialogue")] public string Dialogue;
        [JsonProperty("expiresAt")] public string ExpiresAt;
    }

    public class FulfillVillagerOrderRequest
    {
        [JsonProperty("itemCode")] public string ItemCode;
        [JsonProperty("quantity")] public int Quantity;
    }

    public class FulfillVillagerBundleRequest
    {
        [JsonProperty("bundleId")] public string BundleId;
        [JsonProperty("items")] public List<FulfillVillagerOrderRequest> Items = new();
    }

    public class NpcVisitorDto
    {
        [JsonProperty("visitorRole")] public string VisitorRole;
        [JsonProperty("npcCode")] public string NpcCode;
        [JsonProperty("npcName")] public string NpcName;
        [JsonProperty("greeting")] public string Greeting;
        [JsonProperty("bucketIndex")] public long BucketIndex;
        [JsonProperty("remainingSeconds")] public long RemainingSeconds;
        [JsonProperty("expiresAt")] public string ExpiresAt;
        [JsonProperty("present")] public bool Present = true;
        [JsonProperty("nextWindowAt")] public string NextWindowAt;
        [JsonProperty("secondsUntilNextWindow")] public long SecondsUntilNextWindow;
    }

    public class EnergyConsumeRequest
    {
        [JsonProperty("amount")] public double Amount;
    }

    public class PlayerEnergyResponse
    {
        [JsonProperty("currentEnergy")] public float CurrentEnergy;
        [JsonProperty("maxEnergy")] public float MaxEnergy;
        [JsonProperty("canSleep")] public bool CanSleep;
        [JsonProperty("autoRecoveredByInactivity")] public bool AutoRecoveredByInactivity;
        [JsonProperty("lastActiveAt")] public string LastActiveAt;
    }
}
