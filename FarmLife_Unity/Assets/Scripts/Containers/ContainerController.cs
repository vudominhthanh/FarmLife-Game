using System.Collections.Generic;
using System.Threading.Tasks;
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
        private bool isBatchTransferRunning = false;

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
            if (inventoryController?.Service != null && !inventoryController.Service.IsSyncBusy)
            {
                _ = inventoryController.Service.FetchContainersFromServerAsync();
            }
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

        public void TakeAllToBackpack() => _ = TakeAllToBackpackAsync();

        public async Task TakeAllToBackpackAsync()
        {
            if (isBatchTransferRunning) return;
            var svc = inventoryController?.Service;
            string cid = GetActiveContainer()?.ContainerId;
            if (svc != null && svc.HasPendingDeposits(cid))
            {
                if (!svc.IsSyncBusy) await svc.FetchContainersFromServerAsync();
                if (svc.HasPendingDeposits(cid))
                {
                    GameEvents.TriggerNotification("Đang đồng bộ kho", "Đồ đang cất chưa xác nhận xong, chờ vài giây rồi thử lại.");
                    return;
                }
            }
            var container = GetActiveContainer();
            var bp = inventoryController?.Backpack;
            if (container == null || bp == null || inventoryController == null) return;

            var snapshot = new List<(int slotIdx, string itemCode, short quality)>();
            for (int i = 0; i < container.Capacity; i++)
            {
                var stack = container.GetSlot(i);
                if (stack != null && !stack.IsEmpty)
                {
                    snapshot.Add((i, stack.ItemCode, stack.Quality));
                }
            }
            if (snapshot.Count == 0) return;

            isBatchTransferRunning = true;
            var expectedMinTotals = new Dictionary<string, int>();
            int movedStacks = 0;
            try
            {
                foreach (var entry in snapshot)
                {
                    int actualIdx = FindSlotMatching(container, entry.slotIdx, entry.itemCode, entry.quality);
                    if (actualIdx < 0) continue;

                    bool ok = await inventoryController.QuickTransferAsync(
                        container.ContainerId,
                        actualIdx,
                        GameConstants.CONTAINER_BACKPACK,
                        deferServerRefresh: true);
                    if (!ok) break;

                    movedStacks++;
                    expectedMinTotals[entry.itemCode] = bp.CountTotal(entry.itemCode);
                }

                if (movedStacks > 0 && inventoryController.Service != null)
                {
                    await inventoryController.Service.FinishBatchTransferAsync(
                        container.ContainerId,
                        expectingWithdraw: true,
                        expectedMinBackpackTotals: expectedMinTotals);
                }
            }
            finally
            {
                isBatchTransferRunning = false;
            }
        }

        public void DepositMatchingFromBackpack() => _ = DepositMatchingFromBackpackAsync();

        public async Task DepositMatchingFromBackpackAsync()
        {
            if (isBatchTransferRunning) return;
            var svc = inventoryController?.Service;
            string cid = GetActiveContainer()?.ContainerId;
            if (svc != null && svc.HasPendingDeposits(cid))
            {
                if (!svc.IsSyncBusy) await svc.FetchContainersFromServerAsync();
                if (svc.HasPendingDeposits(cid))
                {
                    GameEvents.TriggerNotification("Đang đồng bộ kho", "Đồ đang cất chưa xác nhận xong, chờ vài giây rồi thử lại.");
                    return;
                }
            }
            var container = GetActiveContainer();
            var bp = inventoryController?.Backpack;
            if (container == null || bp == null || inventoryController == null) return;

            var matchingIndices = new List<int>();
            for (int i = 0; i < bp.Capacity; i++)
            {
                var stack = bp.GetSlot(i);
                if (stack == null || stack.IsEmpty) continue;
                var def = stack.Definition ?? inventoryController.Service?.GetOrCreateDefinition(stack.ItemCode);
                if (def == null || !container.CanAcceptItem(def)) continue;
                matchingIndices.Add(i);
            }

            if (matchingIndices.Count == 0)
            {
                GameEvents.TriggerNotification("Cất đồ nhanh", $"Không có vật phẩm nào phù hợp với {activeContainerData?.Title ?? "kho này"} trong túi đồ.");
                return;
            }

            isBatchTransferRunning = true;
            int movedStacks = 0;
            try
            {
                foreach (int idx in matchingIndices)
                {
                    var stack = bp.GetSlot(idx);
                    if (stack == null || stack.IsEmpty) continue;

                    bool ok = await inventoryController.QuickTransferAsync(
                        GameConstants.CONTAINER_BACKPACK,
                        idx,
                        container.ContainerId,
                        deferServerRefresh: true);
                    if (!ok) break;
                    movedStacks++;
                }

                if (movedStacks > 0 && inventoryController.Service != null)
                {
                    await inventoryController.Service.FinishBatchTransferAsync(
                        container.ContainerId,
                        expectingWithdraw: false);
                }
            }
            finally
            {
                isBatchTransferRunning = false;
            }
        }

        private static int FindSlotMatching(InventoryContainer container, int preferredIdx, string itemCode, short quality)
        {
            var preferred = container.GetSlot(preferredIdx);
            if (preferred != null && !preferred.IsEmpty && preferred.ItemCode == itemCode && preferred.Quality == quality)
            {
                return preferredIdx;
            }
            for (int i = 0; i < container.Capacity; i++)
            {
                var s = container.GetSlot(i);
                if (s != null && !s.IsEmpty && s.ItemCode == itemCode && s.Quality == quality)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
