using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLife.Inventory
{
    /// <summary>
    /// Handles drop events onto InventorySlotUI targets.
    /// </summary>
    public class ItemDropHandler : MonoBehaviour, IDropHandler
    {
        private InventorySlotUI targetSlot;

        private void Awake()
        {
            targetSlot = GetComponent<InventorySlotUI>();
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (targetSlot == null || !ItemDragContext.IsDragging) return;
            if (ItemDragContext.SourceContainerId == targetSlot.ContainerId &&
                ItemDragContext.SourceSlotIndex == targetSlot.SlotIndex) return;

            targetSlot.NotifyDropReceived(ItemDragContext.SourceContainerId, ItemDragContext.SourceSlotIndex);
            ItemDragContext.End();
            if (ItemDragHandler.OverlayInstance != null) ItemDragHandler.OverlayInstance.HideOverlay();
        }
    }
}
