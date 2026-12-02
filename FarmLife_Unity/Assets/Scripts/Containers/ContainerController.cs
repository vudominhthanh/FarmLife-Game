using FarmLife.Core;
using FarmLife.Inventory;
using UnityEngine;

namespace FarmLife.Containers
{
    /// <summary>
    /// Shared controller for Chest, Silo, and Storage containers.
    /// </summary>
    public class ContainerController : MonoBehaviour
    {
        public static ContainerController Instance { get; private set; }

        private InventoryController inventoryController;
        private ContainerData activeContainerData;
        private ItemType? activeStorageFilter = null;

        public ContainerData ActiveContainerData => activeContainerData;
        public ItemType? ActiveStorageFilter => activeStorageFilter;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Bind(InventoryController invCtrl)
        {
            inventoryController = invCtrl;
        }

        private void OnEnable()
        {
            GameEvents.OnOpenContainerRequested += HandleOpenContainerById;
        }

        private void OnDisable()
        {
            GameEvents.OnOpenContainerRequested -= HandleOpenContainerById;
        }

        private void HandleOpenContainerById(string containerId)
        {
            ContainerType type = containerId switch
            {
                GameConstants.CONTAINER_SILO => ContainerType.Silo,
                GameConstants.CONTAINER_STORAGE => ContainerType.Storage,
                _ => ContainerType.Chest
            };
            OpenContainer(ContainerData.CreatePreset(type));
        }

        public void OpenContainer(ContainerData data)
        {
            activeContainerData = data ?? ContainerData.CreatePreset(ContainerType.Chest);
            activeStorageFilter = null;
            GameEvents.TriggerWindowToggled("container_window", true);
        }

        public void CloseContainer()
        {
            activeContainerData = null;
            GameEvents.TriggerWindowToggled("container_window", false);
        }

        public void SetStorageFilter(ItemType? filter)
        {
            activeStorageFilter = filter;
        }

        public InventoryContainer GetActiveContainer()
        {
            if (inventoryController == null || inventoryController.Service == null) return null;
            string id = activeContainerData != null ? activeContainerData.ContainerId : GameConstants.CONTAINER_CHEST;
            return inventoryController.Service.GetContainer(id);
        }

        public bool MoveSlot(string fromCont, int fromIdx, string toCont, int toIdx)
        {
            return inventoryController != null && inventoryController.TransferItem(fromCont, fromIdx, toCont, toIdx);
        }

        public bool QuickTransferToBackpack(int slotIndex)
        {
            if (inventoryController == null || activeContainerData == null) return false;
            return inventoryController.QuickTransfer(activeContainerData.ContainerId, slotIndex, GameConstants.CONTAINER_BACKPACK);
        }

        public void ToggleContainer(ContainerType type)
        {
            var ui = FindAnyObjectByType<ContainerUI>(FindObjectsInactive.Include);
            bool currentlySameOpen = ui != null && ui.IsOpen && activeContainerData != null && activeContainerData.ContainerType == type;
            if (currentlySameOpen) CloseContainer();
            else OpenContainer(ContainerData.CreatePreset(type));
        }

        public void TakeAllToBackpack()
        {
            var container = GetActiveContainer();
            if (container == null || inventoryController == null) return;

            for (int i = 0; i < container.Capacity; i++)
            {
                var stack = container.GetSlot(i);
                if (stack != null && !stack.IsEmpty)
                {
                    inventoryController.QuickTransfer(container.ContainerId, i, GameConstants.CONTAINER_BACKPACK);
                }
            }
        }

        public void DepositMatchingFromBackpack()
        {
            var container = GetActiveContainer();
            var bp = inventoryController?.Backpack;
            if (container == null || bp == null || inventoryController == null) return;

            int movedStacks = 0;
            for (int i = 0; i < bp.Capacity; i++)
            {
                var stack = bp.GetSlot(i);
                if (stack == null || stack.IsEmpty) continue;
                var def = stack.Definition ?? inventoryController.Service?.GetOrCreateDefinition(stack.ItemCode);
                if (def == null || !container.CanAcceptItem(def)) continue;
                if (inventoryController.QuickTransfer(GameConstants.CONTAINER_BACKPACK, i, container.ContainerId))
                {
                    movedStacks++;
                }
            }

            if (movedStacks == 0)
            {
                GameEvents.TriggerNotification("Cat do nhanh", $"Khong co vat pham nao phu hop voi {activeContainerData?.Title ?? "kho nay"} trong tui do.");
            }
        }
    }
}
