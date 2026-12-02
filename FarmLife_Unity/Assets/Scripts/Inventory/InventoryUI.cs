using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.HUD;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Inventory
{
    public class InventoryUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;

        [Header("Backpack Grid")]
        [SerializeField] private Transform backpackSlotParent;
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private List<InventorySlotUI> backpackSlots = new();

        [Header("Info Panel (Shared)")]
        [SerializeField] private ItemInfoPanelUI infoPanel;
        [SerializeField] private Button mailboxButton;
        [SerializeField] private TMP_Text mailboxBadgeText;
        [SerializeField] private Button closeButton;

        private InventoryController controller;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(InventoryController ctrl)
        {
            controller = ctrl;
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (mailboxButton != null)
            {
                mailboxButton.onClick.RemoveAllListeners();
                mailboxButton.onClick.AddListener(() => GameEvents.TriggerWindowToggled("mailbox_window", true));
            }
            Close();
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += HandleWindowToggled;
            GameEvents.OnContainerChanged += HandleContainerChanged;
            GameEvents.OnMailboxUpdated += UpdateMailboxBadge;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnContainerChanged -= HandleContainerChanged;
            GameEvents.OnMailboxUpdated -= UpdateMailboxBadge;
        }

        private void Update()
        {
            if (FarmLifeWindowRouter.Instance != null) return;
            if (Input.GetKeyDown(KeyCode.I)) Toggle();
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "inventory_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void HandleContainerChanged(string containerId)
        {
            if (IsOpen && containerId == GameConstants.CONTAINER_BACKPACK) RefreshUI();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("inventory_window", true);
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("inventory_window", false);
        }

        public void RefreshUI()
        {
            if (controller == null || controller.Backpack == null || backpackSlotParent == null) return;
            var bp = controller.Backpack;

            while (backpackSlots.Count < bp.Capacity)
            {
                GameObject obj = slotPrefab != null
                    ? Instantiate(slotPrefab, backpackSlotParent)
                    : new GameObject($"Slot_{backpackSlots.Count}");
                if (slotPrefab == null) obj.transform.SetParent(backpackSlotParent, false);

                var slotUI = obj.GetComponent<InventorySlotUI>() ?? obj.AddComponent<InventorySlotUI>();
                slotUI.OnSlotClicked += (cId, idx) =>
                {
                    infoPanel?.ShowStack(bp.GetSlot(idx));
                };
                slotUI.OnItemDroppedOnSlot += (fc, fs, tc, ts) => controller.TransferItem(fc, fs, tc, ts);
                backpackSlots.Add(slotUI);
            }

            for (int i = 0; i < backpackSlots.Count; i++)
            {
                bool active = i < bp.Capacity;
                backpackSlots[i].gameObject.SetActive(active);
                if (active)
                {
                    backpackSlots[i].Bind(i, bp.ContainerId, bp.GetSlot(i), i == controller.SelectedHotbarIndex, true);
                }
            }

            UpdateMailboxBadge();
        }

        private void UpdateMailboxBadge()
        {
            if (mailboxBadgeText == null || controller == null || controller.Service == null) return;
            long count = controller.Service.UnclaimedMailboxCount;
            mailboxBadgeText.text = count > 0 ? count.ToString() : string.Empty;
        }
    }
}
