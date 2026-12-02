using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Production
{
    /// <summary>
    /// Windmill UI matching Home.unity layout:
    /// Left: InputItem preview (+ corner qty) -> Animated Arrow (+ countdown timer) -> OutputItem preview (+ corner qty & collect);
    /// Right: Scrollable list of reusable WindmillRecipeRowUI cards with product image, ingredients, duration, -/+ qty & Start button.
    /// </summary>
    public class ProductionUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;

        [Header("Left Preview: Input -> Animated Arrow -> Output")]
        [SerializeField] private Image inputPreviewImage;
        [SerializeField] private TMP_Text inputCornerQtyText;
        [SerializeField] private Image outputPreviewImage;
        [SerializeField] private TMP_Text outputCornerQtyText;
        [SerializeField] private Image arrowImage;
        [SerializeField] private TMP_Text arrowTimerText;
        [SerializeField] private Transform inputSlotsParent;
        [SerializeField] private Transform outputSlotsParent;

        [Header("Right Panel: Recipe Rows")]
        [SerializeField] private Transform recipeListParent;
        [SerializeField] private GameObject recipeCardPrefab;
        [SerializeField] private Slider progressBar;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Button collectAllButton;
        [SerializeField] private Button closeButton;

        private ProductionController controller;
        private InventoryController inventoryController;
        private RecipeData selectedRecipe;
        private int selectedBatchQty = 1;
        private Color baseArrowColor = Color.white;
        private Vector3 baseArrowScale = Vector3.one;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(ProductionController pCtrl, InventoryController iCtrl)
        {
            controller = pCtrl;
            inventoryController = iCtrl;

            if (arrowImage != null)
            {
                baseArrowColor = arrowImage.color;
                baseArrowScale = arrowImage.rectTransform.localScale;
            }

            if (collectAllButton != null)
            {
                collectAllButton.onClick.RemoveAllListeners();
                collectAllButton.onClick.AddListener(() => { controller?.CollectAllOutputs(); RefreshUI(); });
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (controller != null && controller.AvailableRecipes.Count > 0 && selectedRecipe == null)
            {
                selectedRecipe = controller.AvailableRecipes[0];
            }

            Close();
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += HandleWindowToggled;
            GameEvents.OnContainerChanged += HandleContainerChanged;
            GameEvents.OnMachineJobStarted += HandleJobChanged;
            GameEvents.OnMachineJobCompleted += HandleJobDone;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnContainerChanged -= HandleContainerChanged;
            GameEvents.OnMachineJobStarted -= HandleJobChanged;
            GameEvents.OnMachineJobCompleted -= HandleJobDone;
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }

            bool isProcessing = controller != null && controller.ActiveJobs.Count > 0;
            if (isProcessing)
            {
                var job = controller.ActiveJobs[0];
                int remSec = Mathf.CeilToInt(job.RemainingSeconds);
                if (progressBar != null) progressBar.value = job.ProgressNormalized;
                if (progressText != null) progressText.text = $"Dang xay {job.OutputAmount}x {ItemDefinition.GetDefaultVietnameseName(job.OutputItemCode)} ({Mathf.RoundToInt(job.ProgressNormalized * 100f)}%)";

                if (arrowTimerText != null)
                {
                    arrowTimerText.text = job.IsCompleted || remSec <= 0 ? "Xong!" : $"Con {remSec}s";
                }
                AnimateArrowActive();
            }
            else
            {
                if (progressBar != null) progressBar.value = 0f;
                int readyOut = CountReadyOutput();
                if (progressText != null)
                {
                    progressText.text = readyOut > 0
                        ? $"Co {readyOut} thanh pham cho thu hoach!"
                        : "Chon cong thuc & so luong o ben phai.";
                }
                if (arrowTimerText != null)
                {
                    arrowTimerText.text = selectedRecipe != null ? $"{selectedRecipe.DurationInGameMinutes * selectedBatchQty}s" : "San sang";
                }
                ResetArrowVisual();
            }
        }

        private void AnimateArrowActive()
        {
            if (arrowImage == null) return;
            float pulse = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
            arrowImage.color = Color.Lerp(new Color(0.95f, 0.78f, 0.20f, 1f), new Color(0.32f, 0.92f, 0.42f, 1f), pulse);
            float scaleY = 1f + 0.14f * pulse;
            arrowImage.rectTransform.localScale = new Vector3(baseArrowScale.x, baseArrowScale.y * scaleY, baseArrowScale.z);
        }

        private void ResetArrowVisual()
        {
            if (arrowImage == null) return;
            arrowImage.color = baseArrowColor;
            arrowImage.rectTransform.localScale = baseArrowScale;
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "windmill_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void HandleContainerChanged(string id)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleJobChanged(string m, string r) { if (IsOpen) RefreshUI(); }
        private void HandleJobDone(string m, string o, int a) { if (IsOpen) RefreshUI(); }

        public void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("windmill_window", true);
            if (selectedRecipe == null && controller != null && controller.AvailableRecipes.Count > 0)
            {
                selectedRecipe = controller.AvailableRecipes[0];
            }
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("windmill_window", false);
        }

        private void SelectRecipePreview(RecipeData recipe, int batchQty)
        {
            selectedRecipe = recipe;
            selectedBatchQty = Mathf.Max(1, batchQty);
            RefreshPreviewsOnly();
            RefreshRecipeSelectionHighlight();
        }

        public void RefreshUI()
        {
            if (controller == null || inventoryController == null || inventoryController.Service == null) return;

            RefreshPreviewsOnly();

            if (recipeListParent == null) return;
            foreach (Transform child in recipeListParent) Destroy(child.gameObject);

            foreach (var recipe in controller.AvailableRecipes)
            {
                GameObject card = recipeCardPrefab != null
                    ? Instantiate(recipeCardPrefab, recipeListParent)
                    : CreateFallbackRecipeRow(recipeListParent);

                var row = card.GetComponent<WindmillRecipeRowUI>();
                if (row == null) row = card.AddComponent<WindmillRecipeRowUI>();
                var outDef = inventoryController.Service.GetOrCreateDefinition(recipe.OutputItemCode);
                bool isSel = selectedRecipe != null && selectedRecipe.RecipeCode == recipe.RecipeCode;
                row.Bind(
                    recipe,
                    outDef != null ? outDef.Icon : null,
                    SelectRecipePreview,
                    (r, qty) => { SelectRecipePreview(r, qty); controller.StartProcessing(r, qty); RefreshUI(); },
                    isSel
                );
            }
        }

        private void RefreshRecipeSelectionHighlight()
        {
            if (recipeListParent == null) return;
            int idx = 0;
            foreach (Transform child in recipeListParent)
            {
                var bg = child.GetComponent<Image>();
                if (bg != null && idx < controller.AvailableRecipes.Count)
                {
                    bool isSel = selectedRecipe != null && selectedRecipe.RecipeCode == controller.AvailableRecipes[idx].RecipeCode;
                    bg.color = isSel
                        ? new Color(0.28f, 0.44f, 0.28f, 0.96f)
                        : new Color(0.20f, 0.17f, 0.14f, 0.92f);
                }
                idx++;
            }
        }

        private void RefreshPreviewsOnly()
        {
            if (inventoryController == null || inventoryController.Service == null) return;

            var activeJob = controller != null && controller.ActiveJobs.Count > 0 ? controller.ActiveJobs[0] : null;
            string inCode = activeJob != null ? activeJob.InputItemCode : (selectedRecipe != null ? selectedRecipe.InputItemCode : null);
            int inNeed = activeJob != null ? activeJob.InputAmount : (selectedRecipe != null ? selectedRecipe.InputAmount * selectedBatchQty : 0);
            string outCode = activeJob != null ? activeJob.OutputItemCode : (selectedRecipe != null ? selectedRecipe.OutputItemCode : null);
            int outExpected = activeJob != null ? activeJob.OutputAmount : (selectedRecipe != null ? selectedRecipe.OutputAmount * selectedBatchQty : 0);

            // If finished output exists in output container, prioritize showing it in OutputItem!
            var outCont = inventoryController.Service.WindmillOutput;
            int readyCount = 0;
            string readyItemCode = null;
            if (outCont != null)
            {
                for (int i = 0; i < outCont.Capacity; i++)
                {
                    var st = outCont.GetSlot(i);
                    if (st != null && !st.IsEmpty)
                    {
                        readyCount += st.Amount;
                        readyItemCode ??= st.ItemCode;
                    }
                }
            }

            if (inputPreviewImage != null)
            {
                var inDef = !string.IsNullOrEmpty(inCode) ? inventoryController.Service.GetOrCreateDefinition(inCode) : null;
                inputPreviewImage.sprite = inDef != null ? inDef.Icon : null;
                inputPreviewImage.enabled = inputPreviewImage.sprite != null;
            }
            if (inputCornerQtyText != null)
            {
                if (!string.IsNullOrEmpty(inCode))
                {
                    int owned = (inventoryController.Backpack?.CountTotal(inCode) ?? 0) + (inventoryController.Service.WindmillInput?.CountTotal(inCode) ?? 0);
                    inputCornerQtyText.text = $"{owned}/{inNeed}";
                    inputCornerQtyText.color = owned >= inNeed ? Color.white : new Color(1f, 0.4f, 0.4f, 1f);
                }
                else
                {
                    inputCornerQtyText.text = string.Empty;
                }
            }

            string displayOutCode = !string.IsNullOrEmpty(readyItemCode) ? readyItemCode : outCode;
            int displayOutQty = readyCount > 0 ? readyCount : outExpected;
            if (outputPreviewImage != null)
            {
                var outDef = !string.IsNullOrEmpty(displayOutCode) ? inventoryController.Service.GetOrCreateDefinition(displayOutCode) : null;
                outputPreviewImage.sprite = outDef != null ? outDef.Icon : null;
                outputPreviewImage.enabled = outputPreviewImage.sprite != null;
            }
            if (outputCornerQtyText != null)
            {
                outputCornerQtyText.text = displayOutQty > 0 ? $"x{displayOutQty}" : string.Empty;
                outputCornerQtyText.color = readyCount > 0 ? new Color(0.5f, 1f, 0.5f, 1f) : Color.white;
            }

            if (collectAllButton != null)
            {
                collectAllButton.interactable = readyCount > 0 || HasCompletedJobs();
            }
        }

        private bool HasCompletedJobs()
        {
            if (controller == null) return false;
            var jobs = controller.ActiveJobs;
            for (int i = 0; i < jobs.Count; i++)
            {
                if (jobs[i] != null && jobs[i].IsCompleted) return true;
            }
            return false;
        }

        private int CountReadyOutput()
        {
            var outCont = inventoryController?.Service?.WindmillOutput;
            if (outCont == null) return 0;
            int total = 0;
            for (int i = 0; i < outCont.Capacity; i++)
            {
                var st = outCont.GetSlot(i);
                if (st != null && !st.IsEmpty) total += st.Amount;
            }
            return total;
        }

        private static GameObject CreateFallbackRecipeRow(Transform parent)
        {
            var row = new GameObject("RecipeRow", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 56f;
            row.GetComponent<HorizontalLayoutGroup>();
            return row;
        }
    }
}
