using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmLife.Inventory
{
    public static class ItemDragContext
    {
        public static bool IsDragging { get; private set; }
        public static string SourceContainerId { get; private set; }
        public static int SourceSlotIndex { get; private set; }
        public static FarmItemStack DraggedStack { get; private set; }

        public static void Begin(string containerId, int slotIndex, FarmItemStack stack)
        {
            IsDragging = true;
            SourceContainerId = containerId;
            SourceSlotIndex = slotIndex;
            DraggedStack = stack;
        }

        public static void End()
        {
            IsDragging = false;
            SourceContainerId = string.Empty;
            SourceSlotIndex = -1;
            DraggedStack = null;
        }
    }

    /// <summary>
    /// Handles drag events on InventorySlotUI AND manages DragIcon overlay on DragIcon GameObject.
    /// Preserves DragIconUI.cs.meta GUID when moved cleanly.
    /// </summary>
    public class ItemDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public static ItemDragHandler OverlayInstance { get; private set; }

        [Header("Only set when attached to DragIcon GameObject")]
        [SerializeField] private bool isOverlayObject = false;
        private Image overlayImage;
        private InventorySlotUI ownerSlot;

        private void Awake()
        {
            RegisterOverlayIfNeeded();
        }

        public void RegisterOverlayIfNeeded()
        {
            ownerSlot = GetComponent<InventorySlotUI>();
            if (ownerSlot == null)
            {
                // Attached to DragIcon GameObject in Canvas
                isOverlayObject = true;
                OverlayInstance = this;
                overlayImage = GetComponent<Image>();
                if (overlayImage != null) overlayImage.raycastTarget = false;
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (isOverlayObject && gameObject.activeSelf)
            {
                transform.position = Input.mousePosition;
            }
        }

        public void ShowOverlay(Sprite sprite)
        {
            if (!isOverlayObject || overlayImage == null) return;
            overlayImage.sprite = sprite;
            overlayImage.enabled = sprite != null;
            gameObject.SetActive(true);
        }

        public void HideOverlay()
        {
            if (!isOverlayObject) return;
            if (overlayImage != null) overlayImage.enabled = false;
            gameObject.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (ownerSlot == null || ownerSlot.CurrentStack == null || ownerSlot.CurrentStack.IsEmpty) return;

            ItemDragContext.Begin(ownerSlot.ContainerId, ownerSlot.SlotIndex, ownerSlot.CurrentStack);
            if (OverlayInstance != null && ownerSlot.CurrentStack.Definition != null)
            {
                OverlayInstance.ShowOverlay(ownerSlot.CurrentStack.Definition.Icon);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            ItemDragContext.End();
            if (OverlayInstance != null) OverlayInstance.HideOverlay();
        }
    }
}
