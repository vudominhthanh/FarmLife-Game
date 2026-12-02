using FarmLife.Core;
using UnityEngine;

namespace FarmLife.Inventory
{
    /// <summary>
    /// Attached to DropDragManager in Home.unity to supervise DragIcon overlay initialization,
    /// ensure DragIcon renders above all panels, and clear stuck drag state when closing windows.
    /// </summary>
    public class DragDropCoordinator : MonoBehaviour
    {
        [SerializeField] private ItemDragHandler dragOverlay;
        [SerializeField] private InventoryController inventoryController;

        public void Configure(ItemDragHandler overlay, InventoryController ctrl)
        {
            dragOverlay = overlay;
            inventoryController = ctrl;
        }

        private void Awake()
        {
            ResolveOverlay();
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += HandleWindowToggled;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
        }

        private void ResolveOverlay()
        {
            if (dragOverlay == null)
            {
                foreach (var h in FindObjectsByType<ItemDragHandler>(FindObjectsInactive.Include))
                {
                    if (h.GetComponent<InventorySlotUI>() == null)
                    {
                        dragOverlay = h;
                        break;
                    }
                }
            }

            if (dragOverlay != null)
            {
                dragOverlay.RegisterOverlayIfNeeded();
                dragOverlay.transform.SetAsLastSibling();
            }
        }

        private void HandleWindowToggled(string windowId, bool open)
        {
            if (!open && ItemDragContext.IsDragging)
            {
                ItemDragContext.End();
                dragOverlay?.HideOverlay();
            }
            if (open && dragOverlay != null)
            {
                dragOverlay.transform.SetAsLastSibling();
            }
        }
    }
}
