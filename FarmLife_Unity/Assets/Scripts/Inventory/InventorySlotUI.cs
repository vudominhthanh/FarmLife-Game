using System;
using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace FarmLife.Inventory
{
    /// <summary>
    /// Shared slot UI component used by Hotbar, Inventory, Chest, Silo, Storage, and Windmill.
    /// Preserves SlotUI.cs.meta GUID for Slot_UI.prefab & Chest_Slot_UI.prefab compatibility.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("UI References")]
        [FormerlySerializedAs("itemIcon")]
        [SerializeField] private Image iconImage;
        [FormerlySerializedAs("quantityText")]
        [SerializeField] private TMP_Text amountText;
        [FormerlySerializedAs("highlight")]
        [SerializeField] private Image highlightBorder;
        [SerializeField] private TMP_Text timerText;

        private int slotIndex = -1;
        private string containerId;
        private FarmItemStack currentStack;
        private bool showSpoilageTimer = false;

        public event Action<string, int> OnSlotClicked;
        public event Action<string, int, string, int> OnItemDroppedOnSlot;

        public int SlotIndex => slotIndex;
        public string ContainerId => containerId;
        public FarmItemStack CurrentStack => currentStack;

        private void Awake()
        {
            AutoResolveReferences();
            if (GetComponent<ItemDragHandler>() == null) gameObject.AddComponent<ItemDragHandler>();
            if (GetComponent<ItemDropHandler>() == null) gameObject.AddComponent<ItemDropHandler>();
            Refresh(false);
        }

        private void AutoResolveReferences()
        {
            if (iconImage == null)
            {
                var iconTf = transform.Find("Icon") ?? transform.Find("Item_Icon");
                if (iconTf != null) iconImage = iconTf.GetComponent<Image>();
            }
            if (amountText == null)
            {
                var txtTf = transform.Find("Text (TMP)");
                if (txtTf != null) amountText = txtTf.GetComponent<TMP_Text>();
                if (amountText == null) amountText = GetComponentInChildren<TMP_Text>(true);
            }
            if (highlightBorder == null)
            {
                var hlTf = transform.Find("Highlight") ?? transform.Find("HighLight");
                if (hlTf != null) highlightBorder = hlTf.GetComponent<Image>();
            }

            if (iconImage != null) iconImage.raycastTarget = false;
            if (highlightBorder != null) highlightBorder.raycastTarget = false;
            if (amountText != null) amountText.raycastTarget = false;
            if (timerText != null) timerText.raycastTarget = false;
        }

        public void Bind(int index, string contId, FarmItemStack stack, bool isSelected = false, bool displaySpoilage = false)
        {
            AutoResolveReferences();
            slotIndex = index;
            containerId = contId;
            currentStack = stack;
            showSpoilageTimer = displaySpoilage;
            Refresh(isSelected);
        }

        public void Refresh(bool isSelected = false)
        {
            AutoResolveReferences();
            ApplyHighlight(isSelected);

            if (currentStack == null || currentStack.IsEmpty)
            {
                if (iconImage != null)
                {
                    iconImage.sprite = null;
                    iconImage.enabled = false;
                    if (iconImage.gameObject.activeSelf) iconImage.gameObject.SetActive(false);
                }
                if (amountText != null) amountText.text = string.Empty;
                if (timerText != null)
                {
                    timerText.text = string.Empty;
                    timerText.gameObject.SetActive(false);
                }
                return;
            }

            if (iconImage != null)
            {
                Sprite sp = currentStack.Definition != null ? currentStack.Definition.Icon : null;
                bool hasSprite = sp != null;
                if (iconImage.gameObject.activeSelf != hasSprite) iconImage.gameObject.SetActive(hasSprite);
                iconImage.sprite = sp;
                iconImage.enabled = hasSprite;
                iconImage.color = currentStack.AvailableAmount <= 0 ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            }

            if (amountText != null)
            {
                amountText.text = currentStack.Amount > 1 ? $"x{currentStack.Amount}" : string.Empty;
            }

            if (timerText != null)
            {
                if (showSpoilageTimer && currentStack.HasSpoilageTimer)
                {
                    timerText.text = currentStack.GetFreshnessLabel();
                    timerText.gameObject.SetActive(true);
                }
                else
                {
                    timerText.text = string.Empty;
                    timerText.gameObject.SetActive(false);
                }
            }
        }

        public void SetSelected(bool selected)
        {
            AutoResolveReferences();
            ApplyHighlight(selected);
        }

        private void ApplyHighlight(bool selected)
        {
            if (highlightBorder == null) return;
            if (highlightBorder.gameObject.activeSelf != selected)
            {
                highlightBorder.gameObject.SetActive(selected);
            }
            highlightBorder.enabled = selected;
            if (selected && highlightBorder.sprite == null)
            {
                highlightBorder.color = new Color(1f, 0.85f, 0.25f, 0.28f);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            GameEvents.TriggerSlotInspected(containerId, slotIndex);
            OnSlotClicked?.Invoke(containerId, slotIndex);
        }

        public void NotifyDropReceived(string fromContainer, int fromSlot)
        {
            OnItemDroppedOnSlot?.Invoke(fromContainer, fromSlot, containerId, slotIndex);
        }
    }
}
