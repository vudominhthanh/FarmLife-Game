using System.Threading.Tasks;
using FarmLife.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace FarmLife.Inventory
{
    public class InventoryController : MonoBehaviour
    {
        public static InventoryController Instance { get; private set; }

        [Header("Catalog")]
        [FormerlySerializedAs("database")]
        [SerializeField] private ItemDatabase itemDatabase;

        private InventoryService service;
        public InventoryService Service => service;

        public InventoryContainer Backpack => service?.Backpack;
        public InventoryContainer Chest => service?.Chest;
        public InventoryContainer Silo => service?.Silo;
        public InventoryContainer Storage => service?.Storage;
        public int SelectedHotbarIndex { get; private set; } = 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureService();
        }

        public void BindService(InventoryService invService)
        {
            service = invService;
            LoadDatabaseDefinitions();
        }

        private void EnsureService()
        {
            if (service == null)
            {
                service = GetComponent<InventoryService>() ?? gameObject.AddComponent<InventoryService>();
                service.InitializeDefaultContainers();
            }
            LoadDatabaseDefinitions();
        }

        private void LoadDatabaseDefinitions()
        {
            if (itemDatabase == null) itemDatabase = Resources.Load<ItemDatabase>("ItemDatabase");
            if (itemDatabase != null && service != null)
            {
                foreach (var def in itemDatabase.Items) service.RegisterItemDefinition(def);
            }
        }

        public void SelectHotbarSlot(int index)
        {
            if (index < 0 || index >= GameConstants.DEFAULT_HOTBAR_SIZE) return;
            if (SelectedHotbarIndex == index) return;
            SelectedHotbarIndex = index;
            GameEvents.TriggerHotbarSlotSelected(index);
        }

        public FarmItemStack GetSelectedHotbarItem() => Backpack?.GetSlot(SelectedHotbarIndex);

        public bool ConsumeSelectedHotbarItem(int qty = 1)
        {
            if (Backpack == null) return false;
            bool ok = Backpack.RemoveFromSlot(SelectedHotbarIndex, qty);
            if (ok) GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            return ok;
        }

        public bool AddItemToBackpack(string itemCode, int qty, out int remaining, short quality = 100)
        {
            remaining = qty;
            if (service == null || Backpack == null) return false;
            var def = service.GetOrCreateDefinition(itemCode);
            if (def == null) return false;
            remaining = Backpack.AddItem(def, qty, quality);
            GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
            return remaining < qty;
        }

        private static bool IsPlacedServerContainer(string containerId)
        {
            return containerId == GameConstants.CONTAINER_CHEST
                || containerId == GameConstants.CONTAINER_SILO
                || containerId == GameConstants.CONTAINER_STORAGE;
        }

        public bool TransferItem(string fromContainerId, int fromSlotIndex, string toContainerId, int toSlotIndex)
        {
            bool online = FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode;
            if (online && service != null && service.IsSyncBusy)
            {
                GameEvents.TriggerNotification("Đang đồng bộ kho", "Chờ thao tác trước xác nhận xong rồi thử lại.");
                return false;
            }
            if (service == null) return false;
            var fromContainer = service.GetContainer(fromContainerId);
            var toContainer = service.GetContainer(toContainerId);
            if (fromContainer == null || toContainer == null) return false;

            var sourceSlot = fromContainer.GetSlot(fromSlotIndex);
            var targetSlot = toContainer.GetSlot(toSlotIndex);
            if (sourceSlot == null || sourceSlot.IsEmpty || targetSlot == null) return false;

            var def = sourceSlot.Definition ?? service.GetOrCreateDefinition(sourceSlot.ItemCode);
            if (def == null) return false;

            if (!toContainer.CanAcceptItem(def))
            {
                GameEvents.TriggerNotification("Kho không phù hợp", $"{def.DisplayName} không thể cất vào {toContainer.ContainerType}!");
                return false;
            }

            bool isOnline = FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode;

            if (fromContainerId == toContainerId)
            {
                if (fromSlotIndex == toSlotIndex) return false;

                if (isOnline && IsPlacedServerContainer(fromContainerId))
                {
                    GameEvents.TriggerNotification("Không thể đổi vị trí trong kho", "Hãy kéo vật phẩm về Túi đồ rồi thả vào ô mong muốn.");
                    fromContainer.NotifyChanged();
                    GameEvents.TriggerContainerChanged(fromContainerId);
                    return false;
                }

                if (!targetSlot.IsEmpty && targetSlot.ItemCode == sourceSlot.ItemCode && def.IsStackable && targetSlot.Quality == sourceSlot.Quality)
                {
                    int remainder = targetSlot.Add(sourceSlot.Amount);
                    if (remainder == 0) sourceSlot.Clear();
                    else sourceSlot.Remove(sourceSlot.Amount - remainder);
                }
                else
                {
                    fromContainer.SwapSlots(fromSlotIndex, toSlotIndex);
                }
                fromContainer.NotifyChanged();
                GameEvents.TriggerContainerChanged(fromContainerId);
                if (fromContainerId == GameConstants.CONTAINER_BACKPACK)
                {
                    SyncBackpackMoveOnline(fromSlotIndex, toSlotIndex);
                }
                return true;
            }

            if (isOnline && IsPlacedServerContainer(fromContainerId) && IsPlacedServerContainer(toContainerId))
            {
                GameEvents.TriggerNotification("Chuyển qua Túi đồ", "Vui lòng rút vật phẩm về Túi đồ trước khi chuyển sang kho khác.");
                return false;
            }

            string movedCode = sourceSlot.ItemCode;
            int movedAmount = sourceSlot.Amount;
            short movedQuality = sourceSlot.Quality;
            int actuallyMoved;

            if (targetSlot.IsEmpty)
            {
                toContainer.SetSlot(toSlotIndex, sourceSlot.Clone());
                sourceSlot.Clear();
                actuallyMoved = movedAmount;
            }
            else if (targetSlot.ItemCode == sourceSlot.ItemCode && def.IsStackable && !targetSlot.IsFull && targetSlot.Quality == sourceSlot.Quality)
            {
                int remainder = targetSlot.Add(sourceSlot.Amount);
                actuallyMoved = movedAmount - remainder;
                if (actuallyMoved <= 0) return false;
                if (remainder == 0) sourceSlot.Clear();
                else sourceSlot.Remove(actuallyMoved);
            }
            else
            {
                if (isOnline && (IsPlacedServerContainer(fromContainerId) || IsPlacedServerContainer(toContainerId)))
                {
                    GameEvents.TriggerNotification("Ô đích đã có vật phẩm", "Vui lòng thả vào ô trống hoặc ô chứa cùng vật phẩm.");
                    return false;
                }

                var targetDef = targetSlot.Definition ?? service.GetOrCreateDefinition(targetSlot.ItemCode);
                if (targetDef != null && !fromContainer.CanAcceptItem(targetDef))
                {
                    GameEvents.TriggerNotification("Không thể đổi chỗ", $"Kho nguồn không chấp nhận {targetDef.DisplayName}!");
                    return false;
                }

                var temp = sourceSlot.Clone();
                fromContainer.SetSlot(fromSlotIndex, targetSlot.Clone());
                toContainer.SetSlot(toSlotIndex, temp);
                actuallyMoved = movedAmount;
            }

            fromContainer.NotifyChanged();
            toContainer.NotifyChanged();
            GameEvents.TriggerContainerChanged(fromContainerId);
            GameEvents.TriggerContainerChanged(toContainerId);
            _ = SyncTransferOnlineAsync(fromContainerId, fromSlotIndex, toContainerId, toSlotIndex, movedCode, actuallyMoved, movedQuality, false);
            return true;
        }

        public bool QuickTransfer(string fromContainerId, int fromSlotIndex, string toContainerId)
        {
            bool online = FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode;
            if (online && service != null && service.IsSyncBusy)
            {
                GameEvents.TriggerNotification("Đang đồng bộ kho", "Chờ thao tác trước xác nhận xong rồi thử lại.");
                return false;
            }
            if (!TryApplyQuickTransferLocal(fromContainerId, fromSlotIndex, toContainerId, out string itemCode, out int qty, out short quality))
            {
                return false;
            }
            _ = SyncTransferOnlineAsync(fromContainerId, fromSlotIndex, toContainerId, -1, itemCode, qty, quality, false);
            return true;
        }

        public async Task<bool> QuickTransferAsync(string fromContainerId, int fromSlotIndex, string toContainerId, bool deferServerRefresh = false)
        {
            if (!TryApplyQuickTransferLocal(fromContainerId, fromSlotIndex, toContainerId, out string itemCode, out int qty, out short quality))
            {
                return false;
            }
            return await SyncTransferOnlineAsync(fromContainerId, fromSlotIndex, toContainerId, -1, itemCode, qty, quality, deferServerRefresh);
        }

        private bool TryApplyQuickTransferLocal(string fromContainerId, int fromSlotIndex, string toContainerId, out string movedCode, out int actuallyMoved, out short movedQual)
        {
            movedCode = null;
            actuallyMoved = 0;
            movedQual = 100;

            if (service == null) return false;
            var fromContainer = service.GetContainer(fromContainerId);
            var toContainer = service.GetContainer(toContainerId);
            if (fromContainer == null || toContainer == null) return false;

            var slot = fromContainer.GetSlot(fromSlotIndex);
            if (slot == null || slot.IsEmpty) return false;

            var def = slot.Definition ?? service.GetOrCreateDefinition(slot.ItemCode);
            if (def == null || !toContainer.CanAcceptItem(def))
            {
                GameEvents.TriggerNotification("Kho không phù hợp", $"Vật phẩm không hợp lệ với kho {toContainer.ContainerType}!");
                return false;
            }

            movedCode = slot.ItemCode;
            int movedQty = slot.Amount;
            movedQual = slot.Quality;

            int remaining = toContainer.AddItem(def, slot.Amount, slot.Quality);
            actuallyMoved = movedQty - remaining;
            if (actuallyMoved <= 0)
            {
                GameEvents.TriggerNotification("Kho đã đầy", $"{toContainer.ContainerType} không còn đủ chỗ chứa!");
                return false;
            }

            if (remaining == 0) slot.Clear();
            else slot.Remove(actuallyMoved);

            fromContainer.NotifyChanged();
            toContainer.NotifyChanged();
            GameEvents.TriggerContainerChanged(fromContainerId);
            GameEvents.TriggerContainerChanged(toContainerId);
            return true;
        }

        private void SyncBackpackMoveOnline(int fromSlotIndex, int toSlotIndex)
        {
            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode)
            {
                _ = service?.MoveSlotAsync(fromSlotIndex, toSlotIndex);
            }
        }

        private async Task<bool> SyncTransferOnlineAsync(string fromCont, int fromSlot, string toCont, int toSlot, string itemCode, int qty, short quality, bool deferFullRefresh)
        {
            if (!FarmLife.Core.Network.AuthManager.IsLoggedIn || FarmLife.Core.Network.AuthManager.IsOfflineMode || service == null) return true;
            bool isFromBag = fromCont == GameConstants.CONTAINER_BACKPACK;
            bool isToContainer = IsPlacedServerContainer(toCont);
            bool isToBag = toCont == GameConstants.CONTAINER_BACKPACK;
            bool isFromContainer = IsPlacedServerContainer(fromCont);

            if (isFromBag && isToContainer)
            {
                return await service.TransferContainerServerAsync(toCont, itemCode, qty, true, quality, toSlot >= 0 ? (int?)toSlot : null, deferFullRefresh);
            }
            if (isFromContainer && isToBag)
            {
                return await service.TransferContainerServerAsync(fromCont, itemCode, qty, false, quality, null, deferFullRefresh);
            }
            return true;
        }

        public void AdvanceSpoilageTick(int gameMinutes)
        {
            if (service == null) return;
            AdvanceContainerSpoilage(Backpack, gameMinutes);
            AdvanceContainerSpoilage(Chest, gameMinutes);
            // Silo & Storage: Silo is protected; Storage doesn't store fresh crops
        }

        private void AdvanceContainerSpoilage(InventoryContainer container, int minutes)
        {
            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode) return;
            if (container == null || container.IsSpoilageProtected) return;
            bool anySpoiled = false;
            for (int i = 0; i < container.Slots.Count; i++)
            {
                if (container.Slots[i].AdvanceSpoilage(minutes, false)) anySpoiled = true;
            }
            if (anySpoiled)
            {
                container.NotifyChanged();
                GameEvents.TriggerContainerChanged(container.ContainerId);
                GameEvents.TriggerNotification("Nông sản bị hỏng!", "Một số nông sản để ngoài Silo đã giảm chất lượng/số lượng!");
            }
        }
    }
}
