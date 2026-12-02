using System;
using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Production
{
    /// <summary>
    /// Reusable horizontal row component attached to Windmill_Recipe_Row.prefab inside Windmills RecipeList.
    /// Layout: [Product Icon] | [Product Name + Ingredients + Time] | [- Qty +] | [Start]
    /// </summary>
    public class WindmillRecipeRowUI : MonoBehaviour
    {
        [SerializeField] private Button selectRowButton;
        [SerializeField] private Image productIconImage;
        [SerializeField] private TMP_Text recipeInfoText;
        [SerializeField] private Button minusButton;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button startButton;

        private RecipeData recipe;
        private int selectedQty = 1;
        private Action<RecipeData, int> onRowSelected;
        private Action<RecipeData, int> onStartClicked;

        public void Bind(
            RecipeData data,
            Sprite productIcon,
            Action<RecipeData, int> onSelect,
            Action<RecipeData, int> onStart,
            bool isSelected)
        {
            recipe = data;
            onRowSelected = onSelect;
            onStartClicked = onStart;

            if (productIconImage != null)
            {
                productIconImage.sprite = productIcon;
                productIconImage.enabled = productIcon != null;
            }

            if (recipeInfoText != null && recipe != null)
            {
                string outName = ItemDefinition.GetDefaultVietnameseName(recipe.OutputItemCode);
                string inName = ItemDefinition.GetDefaultVietnameseName(recipe.InputItemCode);
                recipeInfoText.text = $"<b>{outName}</b>\nCan: {recipe.InputAmount}x {inName} | {recipe.DurationInGameMinutes}s";
            }

            if (selectRowButton == null) selectRowButton = GetComponent<Button>();
            if (selectRowButton != null)
            {
                selectRowButton.onClick.RemoveAllListeners();
                selectRowButton.onClick.AddListener(() => onRowSelected?.Invoke(recipe, selectedQty));
            }

            if (minusButton != null)
            {
                minusButton.onClick.RemoveAllListeners();
                minusButton.onClick.AddListener(() => ChangeQty(-1));
            }

            if (plusButton != null)
            {
                plusButton.onClick.RemoveAllListeners();
                plusButton.onClick.AddListener(() => ChangeQty(1));
            }

            if (startButton != null)
            {
                startButton.onClick.RemoveAllListeners();
                startButton.onClick.AddListener(() => onStartClicked?.Invoke(recipe, selectedQty));
            }

            var bg = GetComponent<Image>();
            if (bg != null)
            {
                bg.color = isSelected
                    ? new Color(0.28f, 0.44f, 0.28f, 0.96f)
                    : new Color(0.20f, 0.17f, 0.14f, 0.92f);
            }

            RefreshQtyLabel();
        }

        private void ChangeQty(int delta)
        {
            selectedQty = Mathf.Clamp(selectedQty + delta, 1, 20);
            RefreshQtyLabel();
            onRowSelected?.Invoke(recipe, selectedQty);
        }

        private void RefreshQtyLabel()
        {
            if (quantityText != null) quantityText.text = selectedQty.ToString();
        }
    }
}
