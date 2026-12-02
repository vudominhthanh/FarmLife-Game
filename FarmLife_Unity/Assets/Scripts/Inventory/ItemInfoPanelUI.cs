using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Inventory
{
    /// <summary>
    /// Shared Item Info Panel used by Inventory, Chest, Silo, and Storage UI.
    /// </summary>
    public class ItemInfoPanelUI : MonoBehaviour
    {
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text itemNameText;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private TMP_Text qualityText;
        [SerializeField] private TMP_Text priceAndSourceText;
        [SerializeField] private TMP_Text spoilageText;
        [SerializeField] private TMP_Text descriptionText;

        public void ShowStack(FarmItemStack stack)
        {
            if (stack == null || stack.IsEmpty)
            {
                Clear();
                return;
            }

            var def = stack.Definition;
            if (itemIcon != null)
            {
                itemIcon.sprite = def != null ? def.Icon : null;
                itemIcon.enabled = itemIcon.sprite != null;
            }

            if (itemNameText != null) itemNameText.text = def != null ? def.DisplayName : stack.ItemCode;
            if (quantityText != null) quantityText.text = $"Số lượng: {stack.Amount}";

            if (qualityText != null)
            {
                int stars = stack.Quality >= 90 ? 3 : (stack.Quality >= 70 ? 2 : 1);
                qualityText.text = $"Chất lượng: {new string('⭐', stars)} ({stack.Quality}%)";
            }

            if (priceAndSourceText != null)
            {
                long sell = def != null ? def.BaseSellPrice : 0;
                string src = def != null ? def.SourceDescription : "Nông trại";
                priceAndSourceText.text = $"Nguồn: {src}  |  Giá bán: {sell} Coins";
            }

            if (spoilageText != null)
            {
                if (stack.HasSpoilageTimer)
                {
                    spoilageText.text = $"Hạn bảo quản (ngoài Silo): còn {stack.GetFreshnessLabel()}";
                    spoilageText.gameObject.SetActive(true);
                }
                else
                {
                    spoilageText.text = string.Empty;
                    spoilageText.gameObject.SetActive(false);
                }
            }

            if (descriptionText != null) descriptionText.text = def != null ? def.Description : string.Empty;
        }

        public void Clear()
        {
            if (itemIcon != null) { itemIcon.sprite = null; itemIcon.enabled = false; }
            if (itemNameText != null) itemNameText.text = "Chọn một vật phẩm";
            if (quantityText != null) quantityText.text = string.Empty;
            if (qualityText != null) qualityText.text = string.Empty;
            if (priceAndSourceText != null) priceAndSourceText.text = string.Empty;
            if (spoilageText != null) spoilageText.text = string.Empty;
            if (descriptionText != null) descriptionText.text = string.Empty;
        }
    }
}
