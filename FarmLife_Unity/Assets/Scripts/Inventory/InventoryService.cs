using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using Newtonsoft.Json;
using UnityEngine;

namespace FarmLife.Inventory
{
    /// <summary>
    /// Handles inventory synchronization with Economy Service (/api/v1/inventory/me, /api/v1/mailbox, STOMP /user/queue/inventory).
    /// </summary>
    public class InventoryService : MonoBehaviour
    {
        private readonly Dictionary<string, InventoryContainer> containers = new();
        private readonly Dictionary<string, ItemDefinition> itemCatalog = new();
        private readonly List<MailboxItemResponse> mailboxItems = new();
        private readonly Dictionary<string, string> containerObjectIds = new();

        public int SelectedHotbarIndex { get; private set; } = 0;
        public long UnclaimedMailboxCount { get; private set; } = 0;
        public IReadOnlyList<MailboxItemResponse> MailboxItems => mailboxItems;

        public InventoryContainer Backpack => GetContainer(GameConstants.CONTAINER_BACKPACK);
        public InventoryContainer Chest => GetContainer(GameConstants.CONTAINER_CHEST);
        public InventoryContainer Silo => GetContainer(GameConstants.CONTAINER_SILO);
        public InventoryContainer Storage => GetContainer(GameConstants.CONTAINER_STORAGE);
        public InventoryContainer WindmillInput => GetContainer(GameConstants.CONTAINER_WINDMILL_IN);
        public InventoryContainer WindmillOutput => GetContainer(GameConstants.CONTAINER_WINDMILL_OUT);

        private void Awake()
        {
            InitializeDefaultContainers();
        }

        public void InitializeDefaultContainers()
        {
            EnsureContainer(GameConstants.CONTAINER_BACKPACK, ContainerType.Backpack, GameConstants.DEFAULT_BACKPACK_SIZE);
            EnsureContainer(GameConstants.CONTAINER_CHEST, ContainerType.Chest, GameConstants.DEFAULT_CHEST_SIZE);
            EnsureContainer(GameConstants.CONTAINER_SILO, ContainerType.Silo, GameConstants.DEFAULT_SILO_SIZE);
            EnsureContainer(GameConstants.CONTAINER_STORAGE, ContainerType.Storage, GameConstants.DEFAULT_STORAGE_SIZE);
            EnsureContainer(GameConstants.CONTAINER_WINDMILL_IN, ContainerType.MachineInput, GameConstants.DEFAULT_MACHINE_SLOTS);
            EnsureContainer(GameConstants.CONTAINER_WINDMILL_OUT, ContainerType.MachineOutput, GameConstants.DEFAULT_MACHINE_SLOTS);
        }

        private void EnsureContainer(string id, ContainerType type, int cap)
        {
            if (!containers.ContainsKey(id)) containers[id] = new InventoryContainer(id, type, cap);
        }

        public void RegisterItemDefinition(ItemDefinition def)
        {
            if (def != null && !string.IsNullOrEmpty(def.ItemCode)) itemCatalog[def.ItemCode] = def;
        }

        public ItemDefinition GetOrCreateDefinition(string itemCode, string fallbackName = null, ItemType? fallbackType = null)
        {
            if (string.IsNullOrEmpty(itemCode)) return null;
            if (itemCatalog.TryGetValue(itemCode, out var existing)) return existing;

            ItemType cat = fallbackType ?? ItemDefinition.InferCategoryFromCode(itemCode);
            string disp = string.IsNullOrEmpty(fallbackName) ? ItemDefinition.GetDefaultVietnameseName(itemCode) : fallbackName;
            var runtimeDef = ItemDefinition.CreateRuntime(itemCode, disp, cat);
            itemCatalog[itemCode] = runtimeDef;
            return runtimeDef;
        }

        public ItemDefinition GetItemDefinition(string itemCode)
        {
            if (string.IsNullOrEmpty(itemCode)) return null;
            itemCatalog.TryGetValue(itemCode, out var def);
            return def;
        }

        public InventoryContainer GetContainer(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            containers.TryGetValue(id, out var c);
            return c;
        }

        public void RegisterRealtimeHandlers()
        {
            if (StompClient.Instance != null)
            {
                StompClient.Instance.Subscribe(ApiEndpoints.WsQueueInventory, HandleRealtimeInventoryEvent);
            }
        }

        private void HandleRealtimeInventoryEvent(string json)
        {
            try
            {
                var evt = JsonConvert.DeserializeObject<InventoryUpdatedEventDto>(json);
                if (evt == null) return;

                if (evt.OverflowToMailbox)
                {
                    GameEvents.TriggerNotification("Túi đồ đầy", "Vật phẩm tràn đã được chuyển vào Hòm Thư (Mailbox)!");
                    _ = FetchMailboxAsync();
                }

                // Sync authoritative slots from server
                _ = FetchInventoryAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InventoryService] Realtime parse error: {ex.Message}");
            }
        }

        public async Task<bool> FetchInventoryAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return false;

            var res = await ApiClient.Instance.GetAsync<InventoryResponse>(ApiEndpoints.InventoryMe);
            if (!res.IsSuccess || res.Data == null) return false;

            UnclaimedMailboxCount = res.Data.UnclaimedMailboxCount;
            var bp = Backpack;
            bp.ClearAll();

            if (res.Data.Slots != null)
            {
                foreach (var s in res.Data.Slots)
                {
                    if (s.SlotIndex < 0 || s.SlotIndex >= bp.Capacity) continue;
                    var cat = ParseCategory(s.Category);
                    var def = GetOrCreateDefinition(s.ItemCode, s.ItemName, cat);
                    var stack = new FarmItemStack(s.ItemCode, s.Quantity, def, s.Quality, s.LockedQuantity);
                    bp.SetSlot(s.SlotIndex, stack);
                }
            }

            bp.NotifyChanged();
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            GameEvents.TriggerInventorySynced();
            return true;
        }

        public async Task FetchMailboxAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;

            var res = await ApiClient.Instance.GetAsync<List<MailboxItemResponse>>(ApiEndpoints.Mailbox);
            if (res.IsSuccess && res.Data != null)
            {
                mailboxItems.Clear();
                mailboxItems.AddRange(res.Data);
                UnclaimedMailboxCount = mailboxItems.Count;
                GameEvents.TriggerMailboxUpdated();
            }
        }

        public async Task<bool> ClaimMailItemAsync(string mailId)
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return false;

            var res = await ApiClient.Instance.PostAsync<object, ClaimMailboxResponse>(ApiEndpoints.MailboxClaim(mailId), null);
            if (res.IsSuccess && res.Data != null && res.Data.Success)
            {
                GameEvents.TriggerNotification("Nhận thư thành công", $"Đã nhận {res.Data.Quantity}x {res.Data.ItemCode}");
                await Task.WhenAll(FetchMailboxAsync(), FetchInventoryAsync());
                return true;
            }

            GameEvents.TriggerNotification("Không thể nhận", res.Data?.Message ?? res.FriendlyErrorMessage);
            return false;
        }

        public async Task<bool> ClaimAllMailboxAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return false;

            var res = await ApiClient.Instance.PostAsync<object, List<ClaimMailboxResponse>>(ApiEndpoints.MailboxClaimAll, null);
            if (res.IsSuccess)
            {
                GameEvents.TriggerNotification("Hòm Thư", "Đã nhận tất cả vật phẩm khả dụng.");
                await Task.WhenAll(FetchMailboxAsync(), FetchInventoryAsync());
                return true;
            }

            GameEvents.TriggerNotification("Lỗi hòm thư", res.FriendlyErrorMessage);
            return false;
        }

        private ItemType ParseCategory(string cat)
        {
            if (string.IsNullOrEmpty(cat)) return ItemType.Material;
            if (Enum.TryParse(cat, true, out ItemType parsed)) return parsed;
            return cat.ToLowerInvariant() switch
            {
                "food" => ItemType.Consumable,
                "animal" => ItemType.AnimalProduct,
                _ => ItemType.Material
            };
        }

        public async Task FetchCatalogAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;
            var res = await ApiClient.Instance.GetAsync<List<ItemCatalogDto>>(ApiEndpoints.InventoryCatalog);
            if (!res.IsSuccess || res.Data == null) return;

            foreach (var dto in res.Data)
            {
                if (dto == null || string.IsNullOrEmpty(dto.ItemCode)) continue;
                var cat = ParseCategory(dto.Category);
                Sprite existingSprite = itemCatalog.TryGetValue(dto.ItemCode, out var existing) ? existing.Icon : null;
                if (existingSprite == null && dto.ItemCode == "seed_carrot" && itemCatalog.TryGetValue("carrot_01", out var legacyCarrot))
                    existingSprite = legacyCarrot.Icon;

                var def = ItemDefinition.CreateRuntime(dto.ItemCode, dto.Name, cat, Math.Max(1, dto.BaseValue), existingSprite);
                itemCatalog[dto.ItemCode] = def;
            }
        }

        public async Task<bool> MoveSlotAsync(int fromSlotIndex, int toSlotIndex, int? qty = null)
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return false;
            var req = new MoveSlotRequest { FromSlotIndex = fromSlotIndex, ToSlotIndex = toSlotIndex, Quantity = qty };
            var res = await ApiClient.Instance.PostAsync<MoveSlotRequest, InventoryResponse>(ApiEndpoints.InventoryMove, req);
            if (res.IsSuccess)
            {
                await FetchInventoryAsync();
                return true;
            }
            GameEvents.TriggerNotification("Khong the di chuyen o", res.FriendlyErrorMessage);
            await FetchInventoryAsync();
            return false;
        }

        public async Task FetchContainersFromServerAsync()
        {
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return;

            var res = await ApiClient.Instance.GetAsync<List<PlacedObjectResponse>>(ApiEndpoints.FarmObjects(farmId));
            if (!res.IsSuccess || res.Data == null) return;

            foreach (var obj in res.Data)
            {
                if (obj == null || string.IsNullOrEmpty(obj.ObjectCode)) continue;
                string code = obj.ObjectCode.ToLowerInvariant();
                string containerId = code.Contains("silo") ? GameConstants.CONTAINER_SILO
                    : code.Contains("storage") ? GameConstants.CONTAINER_STORAGE
                    : code.Contains("chest") ? GameConstants.CONTAINER_CHEST
                    : null;
                if (containerId == null) continue;

                containerObjectIds[containerId] = obj.ObjectId;
                var cont = GetContainer(containerId);
                if (cont == null) continue;

                cont.ClearAll();
                if (obj.StateMetadata != null && obj.StateMetadata.TryGetValue("items", out var rawItems) && rawItems != null)
                {
                    try
                    {
                        var itemList = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(JsonConvert.SerializeObject(rawItems));
                        if (itemList != null)
                        {
                            int nextIdx = 0;
                            foreach (var entry in itemList)
                            {
                                string itemCode = entry.TryGetValue("itemCode", out var ic) ? ic?.ToString() : null;
                                int qty = entry.TryGetValue("quantity", out var qv) && qv != null ? Convert.ToInt32(qv) : 0;
                                short qual = entry.TryGetValue("quality", out var ql) && ql != null ? Convert.ToInt16(ql) : (short)100;
                                int slotIdx = entry.TryGetValue("slotIndex", out var si) && si != null ? Convert.ToInt32(si) : nextIdx;
                                if (string.IsNullOrEmpty(itemCode) || qty <= 0) continue;

                                var def = GetOrCreateDefinition(itemCode);
                                if (slotIdx >= 0 && slotIdx < cont.Capacity)
                                    cont.SetSlot(slotIdx, new FarmItemStack(itemCode, qty, def, qual));
                                else
                                    cont.AddItem(def, qty, qual);
                                nextIdx++;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[InventoryService] Container parse warning ({containerId}): {ex.Message}");
                    }
                }
                cont.NotifyChanged();
                GameEvents.TriggerContainerChanged(containerId);
            }
        }

        public async Task<bool> TransferContainerServerAsync(string containerId, string itemCode, int quantity, bool isDeposit, short quality = 100, int? targetSlot = null)
        {
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return false;
            if (!containerObjectIds.TryGetValue(containerId, out var objectId) || string.IsNullOrEmpty(objectId))
            {
                await FetchContainersFromServerAsync();
                if (!containerObjectIds.TryGetValue(containerId, out objectId)) return false;
            }

            string endpoint = isDeposit
                ? ApiEndpoints.FarmObjectDeposit(farmId, objectId)
                : ApiEndpoints.FarmObjectWithdraw(farmId, objectId);
            var req = new ContainerTransferRequest { ItemCode = itemCode, Quantity = quantity, Quality = quality, SlotIndex = targetSlot };
            var res = await ApiClient.Instance.PostAsync<ContainerTransferRequest, PlacedObjectResponse>(endpoint, req);
            if (!res.IsSuccess)
            {
                GameEvents.TriggerNotification("Chuyen vat pham that bai", res.FriendlyErrorMessage);
                return false;
            }

            await Task.Delay(550);
            await Task.WhenAll(FetchInventoryAsync(), FetchContainersFromServerAsync());
            return true;
        }
    }
}
