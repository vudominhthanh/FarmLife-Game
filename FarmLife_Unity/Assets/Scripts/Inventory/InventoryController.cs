using FarmLife.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace FarmLife.Inventory
{
    /// <summary>
    /// Coordinates Backpack, Hotbar, Containers, and Drag-Drop actions.
    /// </summary>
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

        public bool TransferItem(string fromContainerId, int fromSlotIndex, string toContainerId, int toSlotIndex)
        {
            if (service == null) return false;
            var fromContainer = service.GetContainer(fromContainerId);
            var toContainer = service.GetContainer(toContainerId);
            if (fromContainer == null || toContainer == null) return false;

            var sourceSlot = fromContainer.GetSlot(fromSlotIndex);
            var targetSlot = toContainer.GetSlot(toSlotIndex);
            if (sourceSlot == null || sourceSlot.IsEmpty) return false;

            var def = sourceSlot.Definition ?? service.GetOrCreateDefinition(sourceSlot.ItemCode);
            if (def == null) return false;

            if (!toContainer.CanAcceptItem(def))
            {
                GameEvents.TriggerNotification("Kho không phù hợp", $"{def.DisplayName} không thể cất vào {toContainer.ContainerType}!");
                return false;
            }

            if (fromContainerId == toContainerId)
            {
                if (!targetSlot.IsEmpty && targetSlot.ItemCode == sourceSlot.ItemCode && def.IsStackable)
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

            string movedCode = sourceSlot.ItemCode;
            int movedAmount = sourceSlot.Amount;
            short movedQuality = sourceSlot.Quality;

            if (targetSlot.IsEmpty)
            {
                toContainer.SetSlot(toSlotIndex, sourceSlot.Clone());
                sourceSlot.Clear();
            }
            else if (targetSlot.ItemCode == sourceSlot.ItemCode && def.IsStackable && !targetSlot.IsFull)
            {
                int remainder = targetSlot.Add(sourceSlot.Amount);
                if (remainder == 0) sourceSlot.Clear();
                else sourceSlot.Remove(sourceSlot.Amount - remainder);
            }
            else
            {
                var targetDef = targetSlot.Definition ?? service.GetOrCreateDefinition(targetSlot.ItemCode);
                if (targetDef != null && !fromContainer.CanAcceptItem(targetDef))
                {
                    GameEvents.TriggerNotification("Không thể đổi chỗ", $"Kho nguồn không chấp nhận {targetDef.DisplayName}!");
                    return false;
                }

                var temp = sourceSlot.Clone();
                fromContainer.SetSlot(fromSlotIndex, targetSlot.Clone());
                toContainer.SetSlot(toSlotIndex, temp);
            }

            fromContainer.NotifyChanged();
            toContainer.NotifyChanged();
            GameEvents.TriggerContainerChanged(fromContainerId);
            GameEvents.TriggerContainerChanged(toContainerId);
            SyncTransferOnline(fromContainerId, fromSlotIndex, toContainerId, toSlotIndex, movedCode, movedAmount, movedQuality);
            return true;
        }

        public bool QuickTransfer(string fromContainerId, int fromSlotIndex, string toContainerId)
        {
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

            string movedCode = slot.ItemCode;
            int movedQty = slot.Amount;
            short movedQual = slot.Quality;

            int remaining = toContainer.AddItem(def, slot.Amount, slot.Quality);
            if (remaining == 0) slot.Clear();
            else slot.Remove(slot.Amount - remaining);

            int actuallyMoved = movedQty - remaining;
            fromContainer.NotifyChanged();
            toContainer.NotifyChanged();
            GameEvents.TriggerContainerChanged(fromContainerId);
            GameEvents.TriggerContainerChanged(toContainerId);
            if (actuallyMoved > 0)
            {
                SyncTransferOnline(fromContainerId, fromSlotIndex, toContainerId, -1, movedCode, actuallyMoved, movedQual);
            }
            return true;
        }

        private void SyncBackpackMoveOnline(int fromSlotIndex, int toSlotIndex)
        {
            if (FarmLife.Core.Network.AuthManager.IsLoggedIn && !FarmLife.Core.Network.AuthManager.IsOfflineMode)
            {
                _ = service?.MoveSlotAsync(fromSlotIndex, toSlotIndex);
            }
        }

        private void SyncTransferOnline(string fromCont, int fromSlot, string toCont, int toSlot, string itemCode, int qty, short quality)
        {
            if (!FarmLife.Core.Network.AuthManager.IsLoggedIn || FarmLife.Core.Network.AuthManager.IsOfflineMode || service == null) return;
            bool isFromBag = fromCont == GameConstants.CONTAINER_BACKPACK;
            bool isToContainer = toCont == GameConstants.CONTAINER_CHEST || toCont == GameConstants.CONTAINER_SILO || toCont == GameConstants.CONTAINER_STORAGE;
            bool isToBag = toCont == GameConstants.CONTAINER_BACKPACK;
            bool isFromContainer = fromCont == GameConstants.CONTAINER_CHEST || fromCont == GameConstants.CONTAINER_SILO || fromCont == GameConstants.CONTAINER_STORAGE;

            if (isFromBag && isToContainer)
            {
                _ = service.TransferContainerServerAsync(toCont, itemCode, qty, true, quality, toSlot >= 0 ? (int?)toSlot : null);
            }
            else if (isFromContainer && isToBag)
            {
                _ = service.TransferContainerServerAsync(fromCont, itemCode, qty, false, quality, null);
            }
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
