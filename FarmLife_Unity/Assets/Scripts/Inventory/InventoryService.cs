 using System;
using System.Collections.Generic;
using System.Threading;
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
        private readonly HashSet<string> containersWithPendingDeposits = new();
        private readonly SemaphoreSlim serverSyncSemaphore = new(1, 1);
        private int activeSyncOperations = 0;
        private bool deferredRealtimeSync = false;

        public bool IsSyncBusy => Volatile.Read(ref activeSyncOperations) > 0;

        public bool HasPendingDeposits(string containerId) => containersWithPendingDeposits.Contains(containerId);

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

                if (Volatile.Read(ref activeSyncOperations) > 0 || containersWithPendingDeposits.Count > 0)
                {
                    deferredRealtimeSync = true;
                    return;
                }

                // Sync authoritative slots from server when idle
                _ = FetchInventoryAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InventoryService] Realtime parse error: {ex.Message}");
            }
        }

        public async Task<bool> FetchInventoryAsync(bool force = false)
        {
            if (!force && IsSyncBusy) { deferredRealtimeSync = true; return false; }
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return false;

            var res = await ApiClient.Instance.GetAsync<InventoryResponse>(ApiEndpoints.InventoryMe);
            if (!res.IsSuccess || res.Data == null) return false;

            ApplyInventoryResponse(res.Data);
            return true;
        }

        private void ApplyInventoryResponse(InventoryResponse data)
        {
            if (data == null) return;
            UnclaimedMailboxCount = data.UnclaimedMailboxCount;
            var bp = Backpack;
            if (bp == null) return;
            bp.ClearAll(false);

            if (data.Slots != null)
            {
                foreach (var s in data.Slots)
                {
                    if (s.SlotIndex < 0 || s.SlotIndex >= bp.Capacity) continue;
                    var cat = ParseCategory(s.Category);
                    var def = GetOrCreateDefinition(s.ItemCode, s.ItemName, cat);
                    var stack = new FarmItemStack(s.ItemCode, s.Quantity, def, s.Quality, s.LockedQuantity);
                    bp.SetSlot(s.SlotIndex, stack, false);
                }
            }

            bp.NotifyChanged();
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            GameEvents.TriggerInventorySynced();
        }

        private static int CountTotalInResponse(InventoryResponse data, string itemCode)
        {
            if (data?.Slots == null || string.IsNullOrEmpty(itemCode)) return 0;
            int total = 0;
            foreach (var s in data.Slots)
            {
                if (s != null && s.ItemCode == itemCode) total += s.Quantity;
            }
            return total;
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
            Interlocked.Increment(ref activeSyncOperations);
            await serverSyncSemaphore.WaitAsync();
            try
            {
                var req = new MoveSlotRequest { FromSlotIndex = fromSlotIndex, ToSlotIndex = toSlotIndex, Quantity = qty };
                var res = await ApiClient.Instance.PostAsync<MoveSlotRequest, InventoryResponse>(ApiEndpoints.InventoryMove, req);
                if (res.IsSuccess)
                {
                    if (Volatile.Read(ref activeSyncOperations) <= 1)
                    {
                        if (!deferredRealtimeSync && res.Data != null) ApplyInventoryResponse(res.Data);
                        else await FetchInventoryAsync(true);
                        deferredRealtimeSync = false;
                    }
                    return true;
                }
                GameEvents.TriggerNotification("Không thể di chuyển ô", res.FriendlyErrorMessage);
                await FetchInventoryAsync(true);
                deferredRealtimeSync = false;
                return false;
            }
            finally
            {
                Interlocked.Decrement(ref activeSyncOperations);
                serverSyncSemaphore.Release();
            }
        }

        public async Task FetchContainersFromServerAsync(bool force = false)
        {
            if (!force && IsSyncBusy) { deferredRealtimeSync = true; return; }
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return;

            var res = await ApiClient.Instance.GetAsync<List<PlacedObjectResponse>>(ApiEndpoints.FarmObjects(farmId));
            if (!res.IsSuccess || res.Data == null) return;

            foreach (var obj in res.Data)
            {
                ApplyPlacedObjectToContainer(obj);
            }
        }

        private string ResolveContainerId(PlacedObjectResponse obj)
        {
            if (obj == null || string.IsNullOrEmpty(obj.ObjectCode)) return null;
            string code = obj.ObjectCode.ToLowerInvariant();
            if (code.Contains("silo")) return GameConstants.CONTAINER_SILO;
            if (code.Contains("storage")) return GameConstants.CONTAINER_STORAGE;
            if (code.Contains("chest")) return GameConstants.CONTAINER_CHEST;
            return null;
        }

        private bool ApplyPlacedObjectToContainer(PlacedObjectResponse obj)
        {
            string containerId = ResolveContainerId(obj);
            if (containerId == null) return false;

            containerObjectIds[containerId] = obj.ObjectId;
            var cont = GetContainer(containerId);
            if (cont == null) return false;

            cont.ClearAll(false);
            bool hasPending = false;

            if (obj.StateMetadata != null)
            {
                if (obj.StateMetadata.TryGetValue("items", out var rawItems) && rawItems != null)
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
                                PlaceStackIntoContainer(cont, itemCode, qty, qual, def, slotIdx);
                                nextIdx++;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[InventoryService] Container parse warning ({containerId}): {ex.Message}");
                    }
                }

                // Render pendingDeposits immediately so items do not vanish while Kafka reservation resolves
                if (obj.StateMetadata.TryGetValue("pendingDeposits", out var rawPending) && rawPending != null)
                {
                    try
                    {
                        var pendingMap = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, object>>>(JsonConvert.SerializeObject(rawPending));
                        if (pendingMap != null && pendingMap.Count > 0)
                        {
                            foreach (var kv in pendingMap)
                            {
                                var entry = kv.Value;
                                if (entry == null) continue;
                                string itemCode = entry.TryGetValue("itemCode", out var ic) ? ic?.ToString() : null;
                                int qty = entry.TryGetValue("quantity", out var qv) && qv != null ? Convert.ToInt32(qv) : 0;
                                short qual = entry.TryGetValue("quality", out var ql) && ql != null ? Convert.ToInt16(ql) : (short)100;
                                int? slotIdx = entry.TryGetValue("slotIndex", out var si) && si != null ? Convert.ToInt32(si) : (int?)null;
                                if (string.IsNullOrEmpty(itemCode) || qty <= 0) continue;

                                hasPending = true;
                                var def = GetOrCreateDefinition(itemCode);
                                PlaceStackIntoContainer(cont, itemCode, qty, qual, def, slotIdx ?? -1, mergeExistingFirst: true);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[InventoryService] Pending deposit parse warning ({containerId}): {ex.Message}");
                    }
                }
            }

            if (hasPending) containersWithPendingDeposits.Add(containerId);
            else containersWithPendingDeposits.Remove(containerId);

            cont.NotifyChanged();
            GameEvents.TriggerContainerChanged(containerId);
            return hasPending;
        }

        private static void PlaceStackIntoContainer(
            InventoryContainer cont,
            string itemCode,
            int qty,
            short qual,
            ItemDefinition def,
            int preferredSlot,
            bool mergeExistingFirst = false)
        {
            int remaining = qty;
            if (mergeExistingFirst)
            {
                for (int i = 0; i < cont.Capacity && remaining > 0; i++)
                {
                    var existing = cont.GetSlot(i);
                    if (existing != null && !existing.IsEmpty && existing.ItemCode == itemCode && existing.Quality == qual
                        && (def == null || def.IsStackable) && !existing.IsFull)
                    {
                        remaining = existing.Add(remaining);
                    }
                }
                if (remaining <= 0) return;
            }

            if (preferredSlot >= 0 && preferredSlot < cont.Capacity)
            {
                var target = cont.GetSlot(preferredSlot);
                if (target != null && target.IsEmpty)
                {
                    cont.SetSlot(preferredSlot, new FarmItemStack(itemCode, remaining, def, qual), false);
                    return;
                }
                if (target != null && target.ItemCode == itemCode && target.Quality == qual && (def == null || def.IsStackable) && !target.IsFull)
                {
                    remaining = target.Add(remaining);
                    if (remaining <= 0) return;
                }
            }

            for (int i = 0; i < cont.Capacity && remaining > 0; i++)
            {
                var s = cont.GetSlot(i);
                if (s != null && !s.IsEmpty && s.ItemCode == itemCode && s.Quality == qual && (def == null || def.IsStackable) && !s.IsFull)
                {
                    remaining = s.Add(remaining);
                }
            }

            for (int i = 0; i < cont.Capacity && remaining > 0; i++)
            {
                var s = cont.GetSlot(i);
                if (s != null && s.IsEmpty)
                {
                    int maxStack = def != null ? def.MaxStack : 999;
                    int toPlace = Math.Min(remaining, maxStack);
                    cont.SetSlot(i, new FarmItemStack(itemCode, toPlace, def, qual), false);
                    remaining -= toPlace;
                }
            }
        }

        private async Task<bool> WaitForPendingDepositsToClearAsync(string containerId, int maxAttempts = 50, int delayMs = 200)
        {
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (attempt > 0) await Task.Delay(delayMs);
                await FetchContainersFromServerAsync(true);
                if (!containersWithPendingDeposits.Contains(containerId)) return true;
            }
            return !containersWithPendingDeposits.Contains(containerId);
        }

        private async Task<bool> WaitForAnyPendingDepositsToClearAsync(int maxAttempts = 50, int delayMs = 200)
        {
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (containersWithPendingDeposits.Count == 0) return true;
                if (attempt > 0) await Task.Delay(delayMs);
                await FetchContainersFromServerAsync(true);
            }
            return containersWithPendingDeposits.Count == 0;
        }

        private async Task WaitAndApplyWithdrawInventoryAsync(Dictionary<string, int> expectedMinTotals, int maxAttempts = 50, int delayMs = 200)
        {
            if (containersWithPendingDeposits.Count > 0)
            {
                await WaitForAnyPendingDepositsToClearAsync(maxAttempts, delayMs);
            }

            if (expectedMinTotals == null || expectedMinTotals.Count == 0)
            {
                await FetchInventoryAsync(true);
                return;
            }

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                await Task.Delay(delayMs);
                var invRes = await ApiClient.Instance.GetAsync<InventoryResponse>(ApiEndpoints.InventoryMe);
                if (!invRes.IsSuccess || invRes.Data == null) continue;

                bool allSettled = true;
                foreach (var kv in expectedMinTotals)
                {
                    if (CountTotalInResponse(invRes.Data, kv.Key) < kv.Value)
                    {
                        allSettled = false;
                        break;
                    }
                }

                if (allSettled)
                {
                    ApplyInventoryResponse(invRes.Data);
                    return;
                }
            }
        }

        private async Task ReconcileAllStateAsync()
        {
            await Task.WhenAll(FetchInventoryAsync(true), FetchContainersFromServerAsync(true));
            deferredRealtimeSync = false;
        }

        public async Task<bool> TransferContainerServerAsync(
            string containerId,
            string itemCode,
            int quantity,
            bool isDeposit,
            short quality = 100,
            int? targetSlot = null,
            bool deferFullRefresh = false)
        {
            string farmId = AuthManager.FarmId;
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || string.IsNullOrEmpty(farmId) || ApiClient.Instance == null) return false;

            Interlocked.Increment(ref activeSyncOperations);
            await serverSyncSemaphore.WaitAsync();
            try
            {
                if (!containerObjectIds.TryGetValue(containerId, out var objectId) || string.IsNullOrEmpty(objectId))
                {
                    await FetchContainersFromServerAsync(true);
                    if (!containerObjectIds.TryGetValue(containerId, out objectId))
                    {
                        await ReconcileAllStateAsync();
                        return false;
                    }
                }

                // If withdrawing from a container that still has unconfirmed pending deposits, let Kafka commit first
                if (!isDeposit && containersWithPendingDeposits.Contains(containerId))
                {
                    bool cleared = await WaitForPendingDepositsToClearAsync(containerId);
                    if (!cleared)
                    {
                        GameEvents.TriggerNotification("Đang đồng bộ kho", "Đồ đang cất chưa xác nhận xong.");
                        await ReconcileAllStateAsync();
                        return false;
                    }
                }

                int optimisticBackpackTotal = Backpack != null ? Backpack.CountTotal(itemCode) : 0;

                string endpoint = isDeposit
                    ? ApiEndpoints.FarmObjectDeposit(farmId, objectId)
                    : ApiEndpoints.FarmObjectWithdraw(farmId, objectId);
                var req = new ContainerTransferRequest { ItemCode = itemCode, Quantity = quantity, Quality = quality < 0 ? (short)0 : quality, SlotIndex = targetSlot };
                var res = await ApiClient.Instance.PostAsync<ContainerTransferRequest, PlacedObjectResponse>(endpoint, req);
                if (!res.IsSuccess)
                {
                    GameEvents.TriggerNotification("Chuyển vật phẩm thất bại", res.FriendlyErrorMessage);
                    await ReconcileAllStateAsync();
                    return false;
                }

                bool hasPending = res.Data != null && ApplyPlacedObjectToContainer(res.Data);

                // Skip intermediate full refresh when part of a batch or when newer ops are already queued behind us
                if (!deferFullRefresh && Volatile.Read(ref activeSyncOperations) <= 1)
                {
                    if (isDeposit)
                    {
                        bool cleared = containersWithPendingDeposits.Count == 0
                            || await WaitForAnyPendingDepositsToClearAsync();
                        if (cleared) await FetchInventoryAsync(true);
                        deferredRealtimeSync = false;
                    }
                    else
                    {
                        await WaitAndApplyWithdrawInventoryAsync(new Dictionary<string, int> { { itemCode, optimisticBackpackTotal } });
                        await FetchContainersFromServerAsync(true);
                        deferredRealtimeSync = false;
                    }
                }

                return true;
            }
            finally
            {
                Interlocked.Decrement(ref activeSyncOperations);
                serverSyncSemaphore.Release();
            }
        }

        public async Task FinishBatchTransferAsync(string containerId, bool expectingWithdraw, Dictionary<string, int> expectedMinBackpackTotals = null)
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;

            Interlocked.Increment(ref activeSyncOperations);
            await serverSyncSemaphore.WaitAsync();
            try
            {
                if (expectingWithdraw)
                {
                    await WaitAndApplyWithdrawInventoryAsync(expectedMinBackpackTotals);
                    await FetchContainersFromServerAsync(true);
                }
                else
                {
                    bool cleared = !containersWithPendingDeposits.Contains(containerId)
                        || await WaitForPendingDepositsToClearAsync(containerId);
                    if (cleared)
                    {
                        await ReconcileAllStateAsync();
                    }
                    else
                    {
                        GameEvents.TriggerNotification("Đang đồng bộ kho", "Đồ đang cất chưa xác nhận xong, chờ vài giây rồi mở lại kho.");
                    }
                }
                deferredRealtimeSync = false;
            }
            finally
            {
                Interlocked.Decrement(ref activeSyncOperations);
                serverSyncSemaphore.Release();
            }
        }
    }
}
