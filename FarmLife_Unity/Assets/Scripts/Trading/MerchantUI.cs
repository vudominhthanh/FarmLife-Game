using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.Inventory;
using FarmLife.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FarmLife.NPC;

namespace FarmLife.Trading
{
    public class MerchantUI : MonoBehaviour
    {
        [Header("Window Root & Header")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private TMP_Text walletCoinsText;
        [SerializeField] private Button buyTabButton;
        [SerializeField] private Button sellTabButton;
        [SerializeField] private Button closeButton;

        [Header("Buy Tab (Scrollable List using BuyForm template)")]
        [SerializeField] private GameObject buyListRoot;
        [SerializeField] private Transform buyListParent;
        [SerializeField] private GameObject buyRowTemplate;

        [Header("Sell Tab (Scrollable List using SellForm template)")]
        [SerializeField] private GameObject sellListRoot;
        [SerializeField] private Transform sellListParent;
        [SerializeField] private GameObject sellRowTemplate;

        private MerchantController controller;
        private InventoryController inventoryController;
        private PlayerLevelController levelController;
        private bool showingBuyTab = true;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(MerchantController mCtrl, InventoryController iCtrl, PlayerLevelController lCtrl)
        {
            controller = mCtrl;
            inventoryController = iCtrl;
            levelController = lCtrl;

            if (buyRowTemplate != null) buyRowTemplate.SetActive(false);
            if (sellRowTemplate != null) sellRowTemplate.SetActive(false);

            if (buyTabButton != null)
            {
                buyTabButton.onClick.RemoveAllListeners();
                buyTabButton.onClick.AddListener(() => { showingBuyTab = true; RefreshUI(); });
            }
            if (sellTabButton != null)
            {
                sellTabButton.onClick.RemoveAllListeners();
                sellTabButton.onClick.AddListener(() => { showingBuyTab = false; RefreshUI(); });
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            Close();
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += HandleWindowToggled;
            GameEvents.OnMarketUpdated += RefreshIfOpen;
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnContainerChanged += HandleBagChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnMarketUpdated -= RefreshIfOpen;
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnContainerChanged -= HandleBagChanged;
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "merchant_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void HandleCoinsChanged(long total, long delta)
        {
            if (walletCoinsText != null) walletCoinsText.text = $"{total:N0} Coins";
        }

        private void HandleBagChanged(string containerId)
        {
            if (IsOpen && !showingBuyTab && containerId == GameConstants.CONTAINER_BACKPACK) RefreshUI();
        }

        private void RefreshIfOpen() { if (IsOpen) RefreshUI(); }

        private void Update()
        {
            if (FarmLife.HUD.FarmLifeWindowRouter.Instance != null) return;
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.M) && (PauseManager.Instance == null || !PauseManager.Instance.IsPaused)) Open();
        }

        public async void Open()
        {
            var visitor = NpcVisitorManager.Instance;
            if (visitor != null && (!visitor.IsVisitorPresent || visitor.ActiveRole != NpcRoleType.Merchant))
            {
                GameEvents.TriggerNotification("Lily chưa ghé", "Thương Nhân Lily hiện không có mặt. Hãy chờ lượt ghé tiếp theo.");
                Close();
                return;
            }
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("merchant_window", true);
            RefreshWalletLabel();
            RefreshUI();
            if (controller != null) await controller.RefreshMarketPricesAsync();
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("merchant_window", false);
        }

        private void RefreshWalletLabel()
        {
            if (walletCoinsText != null && levelController?.Wallet != null)
            {
                walletCoinsText.text = $"{levelController.Wallet.TotalCoins:N0} Coins";
            }
        }

        public void RefreshUI()
        {
            if (controller == null) return;
            RefreshWalletLabel();

            if (buyRowTemplate != null && buyRowTemplate.activeSelf) buyRowTemplate.SetActive(false);
            if (sellRowTemplate != null && sellRowTemplate.activeSelf) sellRowTemplate.SetActive(false);

            if (buyListRoot != null) buyListRoot.SetActive(showingBuyTab);
            if (sellListRoot != null) sellListRoot.SetActive(!showingBuyTab);

            if (showingBuyTab) PopulateBuyList();
            else PopulateSellList();
        }

        private void PopulateBuyList()
        {
            if (buyListParent == null) return;
            ClearChildrenExceptTemplate(buyListParent, buyRowTemplate);

            if (controller.Offers.Count == 0)
            {
                var emptyGo = new GameObject("EmptyMerchantNotice", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
                emptyGo.transform.SetParent(buyListParent, false);
                emptyGo.GetComponent<LayoutElement>().preferredHeight = 72f;
                var t = emptyGo.GetComponent<TextMeshProUGUI>();
                t.text = "Thương Nhân Lily hiện chưa ghé thăm.\nHãy chờ lượt mới mỗi 30 phút (UTC)!";
                t.fontSize = 20f;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.Normal;
                t.color = Color.white;
                return;
            }

            for (int i = 0; i < controller.Offers.Count; i++)
            {
                var offer = controller.Offers[i];
                long unitPrice = controller.GetDynamicPrice(offer);
                var def = inventoryController?.Service?.GetOrCreateDefinition(offer.ItemCode, offer.DisplayName, ItemDefinition.InferCategoryFromCode(offer.ItemCode));
                int owned = inventoryController?.Backpack != null ? inventoryController.Backpack.CountTotal(offer.ItemCode) : 0;

                GameObject row = SpawnRowFromTemplate(buyRowTemplate, buyListParent, "BuyRow_" + offer.ItemCode, "BuyBtn");
                PopulateRowFields(
                    row,
                    def != null ? def.Icon : null,
                    offer.DisplayName,
                    offer.Stock >= 0 ? $"Còn:{offer.Stock} (Co:{owned})" : $"x1 (Co:{owned})",
                    $"{unitPrice}",
                    offer.IsAvailable ? "Buy" : "Hết",
                    async () => { if (await controller.BuyOfferAsync(offer, 1)) RefreshUI(); }
                );
            }
        }

        private void PopulateSellList()
        {
            if (sellListParent == null || inventoryController?.Backpack == null) return;
            ClearChildrenExceptTemplate(sellListParent, sellRowTemplate);

            var bp = inventoryController.Backpack;
            var grouped = new Dictionary<string, (FarmItemStack sample, int totalQty)>();
            for (int i = 0; i < bp.Capacity; i++)
            {
                var st = bp.GetSlot(i);
                if (st == null || st.IsEmpty) continue;
                var def = st.Definition ?? inventoryController.Service?.GetOrCreateDefinition(st.ItemCode);
                if (def != null && def.Category == ItemType.Tool) continue;

                if (grouped.TryGetValue(st.ItemCode, out var cur))
                    grouped[st.ItemCode] = (cur.sample, cur.totalQty + st.Amount);
                else
                    grouped[st.ItemCode] = (st, st.Amount);
            }

            if (grouped.Count == 0)
            {
                var emptyGo = new GameObject("EmptyNotice", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
                emptyGo.transform.SetParent(sellListParent, false);
                emptyGo.GetComponent<LayoutElement>().preferredHeight = 48f;
                var t = emptyGo.GetComponent<TextMeshProUGUI>();
                t.text = "Trong túi Hotbar không có vật phẩm nào để bán.";
                t.fontSize = 20f;
                t.alignment = TextAlignmentOptions.Center;
                t.color = Color.white;
                return;
            }

            foreach (var kv in grouped)
            {
                string code = kv.Key;
                var sample = kv.Value.sample;
                int totalOwned = kv.Value.totalQty;
                var def = sample.Definition ?? inventoryController.Service?.GetOrCreateDefinition(code);
                string dispName = def != null ? def.DisplayName : ItemDefinition.GetDefaultVietnameseName(code);
                long fallbackSell = def != null ? def.BaseSellPrice : 15;
                long aiPrice = controller.GetSellPrice(code, fallbackSell);

                GameObject row = SpawnRowFromTemplate(sellRowTemplate, sellListParent, "SellRow_" + code, "SellBtn");
                PopulateRowFields(
                    row,
                    def != null ? def.Icon : null,
                    dispName,
                    $"x{totalOwned}",
                    $"{aiPrice}",
                    "Sell",
                    async () => { if (await controller.SellItemFromBackpackAsync(code, 1, aiPrice)) RefreshUI(); }
                );
            }
        }

        private static void ClearChildrenExceptTemplate(Transform parent, GameObject template)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (template != null && child == template) continue;
                Destroy(child);
            }
        }

        private static GameObject SpawnRowFromTemplate(GameObject template, Transform parent, string name, string actionBtnName)
        {
            if (template != null)
            {
                var go = Instantiate(template, parent);
                go.name = name;
                go.SetActive(true);
                var le = go.GetComponent<LayoutElement>();
                if (le == null) le = go.AddComponent<LayoutElement>();
                le.preferredHeight = 100f;
                le.minHeight = 96f;
                return go;
            }

            var fallback = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            fallback.transform.SetParent(parent, false);
            fallback.GetComponent<Image>().color = new Color(0.24f, 0.20f, 0.16f, 0.94f);
            fallback.GetComponent<LayoutElement>().preferredHeight = 84f;
            return fallback;
        }

        private static void PopulateRowFields(GameObject row, Sprite icon, string name, string qtyLabel, string priceLabel,
            string actionBtnFallback, System.Action onAction)
        {
            var itemImg = FindDeepChild(row.transform, "Item")?.GetComponent<Image>();
            if (itemImg != null)
            {
                itemImg.sprite = icon;
                itemImg.enabled = icon != null;
            }

            var infoTxt = FindDeepChild(row.transform, "ItemInform")?.GetComponent<TMP_Text>();
            if (infoTxt != null) infoTxt.text = name;

            var qtyNode = FindDeepChild(row.transform, "Qunatity");
            var qtyTxt = qtyNode != null ? (qtyNode.Find("Text (TMP)")?.GetComponent<TMP_Text>() ?? qtyNode.GetComponent<TMP_Text>()) : null;
            if (qtyTxt != null) qtyTxt.text = qtyLabel;

            var priceNode = FindDeepChild(row.transform, "Price");
            var priceTxt = priceNode != null ? (priceNode.Find("Text (TMP)")?.GetComponent<TMP_Text>() ?? priceNode.GetComponent<TMP_Text>()) : null;
            if (priceTxt != null) priceTxt.text = priceLabel;

            Button btn = (FindDeepChild(row.transform, actionBtnFallback == "Sell" ? "SellBtn" : "BuyBtn")?.GetComponent<Button>())
                      ?? row.GetComponentInChildren<Button>(true);
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => onAction?.Invoke());
            }
        }

        private static Transform FindDeepChild(Transform root, string targetName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t;
            }
            return null;
        }
    }
}
