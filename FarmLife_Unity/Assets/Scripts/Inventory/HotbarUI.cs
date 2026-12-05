using System.Collections.Generic;
using FarmLife.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace FarmLife.Inventory
{
    /// <summary>
    /// 8-slot Hotbar UI at the bottom of the screen. Handles number keys 1-8 and mouse scroll.
    /// </summary>
    public class HotbarUI : MonoBehaviour
    {
        [Header("Slots")]
        [FormerlySerializedAs("slotUIs")]
        [SerializeField] private List<InventorySlotUI> slotViews = new();

        private InventoryController controller;

        public void Bind(InventoryController ctrl)
        {
            controller = ctrl;
            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i] != null)
                {
                    slotViews[i].OnSlotClicked -= HandleSlotClicked;
                    slotViews[i].OnSlotClicked += HandleSlotClicked;
                    slotViews[i].OnItemDroppedOnSlot -= HandleDrop;
                    slotViews[i].OnItemDroppedOnSlot += HandleDrop;
                }
            }
            RefreshHotbar();
        }

        private void OnEnable()
        {
            GameEvents.OnHotbarSlotSelected += HandleHotbarSelected;
            GameEvents.OnContainerChanged += HandleContainerChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnHotbarSlotSelected -= HandleHotbarSelected;
            GameEvents.OnContainerChanged -= HandleContainerChanged;
        }

        private void Start()
        {
            if (controller == null && InventoryController.Instance != null) Bind(InventoryController.Instance);
        }

        private void Update()
        {
            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
            if (controller == null) return;

            for (int i = 0; i < Mathf.Min(9, GameConstants.DEFAULT_HOTBAR_SIZE); i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    controller.SelectHotbarSlot(i);
                    return;
                }
            }
            if (GameConstants.DEFAULT_HOTBAR_SIZE >= 10 && Input.GetKeyDown(KeyCode.Alpha0))
            {
                controller.SelectHotbarSlot(9);
                return;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (scroll > 0.1f)
            {
                int prev = (controller.SelectedHotbarIndex - 1 + GameConstants.DEFAULT_HOTBAR_SIZE) % GameConstants.DEFAULT_HOTBAR_SIZE;
                controller.SelectHotbarSlot(prev);
            }
            else if (scroll < -0.1f)
            {
                int next = (controller.SelectedHotbarIndex + 1) % GameConstants.DEFAULT_HOTBAR_SIZE;
                controller.SelectHotbarSlot(next);
            }
        }

        private void HandleContainerChanged(string containerId)
        {
            if (containerId == GameConstants.CONTAINER_BACKPACK) RefreshHotbar();
        }

        private void HandleHotbarSelected(int selectedIndex)
        {
            for (int i = 0; i < slotViews.Count; i++)
            {
                if (slotViews[i] != null) slotViews[i].SetSelected(i == selectedIndex);
            }
        }

        private void HandleSlotClicked(string containerId, int slotIndex)
        {
            controller?.SelectHotbarSlot(slotIndex);
        }

        private void HandleDrop(string fromCont, int fromSlot, string toCont, int toSlot)
        {
            controller?.TransferItem(fromCont, fromSlot, toCont, toSlot);
        }

        public void RefreshHotbar()
        {
            int count = Mathf.Min(GameConstants.DEFAULT_HOTBAR_SIZE, slotViews.Count);
            var bp = controller?.Backpack;

            for (int i = 0; i < count; i++)
            {
                if (slotViews[i] == null) continue;
                if (!slotViews[i].gameObject.activeSelf) slotViews[i].gameObject.SetActive(true);
                var stack = bp != null && i < bp.Capacity ? bp.GetSlot(i) : null;
                bool selected = controller != null && i == controller.SelectedHotbarIndex;
                slotViews[i].Bind(i, GameConstants.CONTAINER_BACKPACK, stack, selected, displaySpoilage: true);
            }
        }
    }
}
