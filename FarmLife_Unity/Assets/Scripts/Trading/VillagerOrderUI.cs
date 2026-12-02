using FarmLife.Core;
using FarmLife.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Trading
{
    /// <summary>
    /// Bill / Invoice style Villager Order UI attached to NPCVillager in Home.unity.
    /// Lists 1 to 5 randomized product lines cloned from SellForm, a horizontal divider, Total Reward,
    /// and Accept / Decline buttons.
    /// </summary>
    public class VillagerOrderUI : MonoBehaviour
    {
        [Header("Window Root & Invoice Parts")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private TMP_Text villagerTitleText;
        [SerializeField] private Transform invoiceLinesParent;
        [SerializeField] private GameObject lineRowTemplate;
        [SerializeField] private TMP_Text totalRewardText;
        [SerializeField] private Button acceptSellButton;
        [SerializeField] private Button declineButton;
        [SerializeField] private Button closeButton;

        private VillagerOrderController controller;
        private InventoryController inventoryController;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(VillagerOrderController voCtrl, InventoryController invCtrl)
        {
            controller = voCtrl;
            inventoryController = invCtrl;

            if (lineRowTemplate != null) lineRowTemplate.SetActive(false);

            if (acceptSellButton != null)
            {
                acceptSellButton.onClick.RemoveAllListeners();
                acceptSellButton.onClick.AddListener(async () =>
                {
                    if (controller != null && await controller.FulfillAllPendingBundleAsync())
                    {
                        Close();
                    }
                    else
                    {
                        RefreshUI();
                    }
                });
            }
            if (declineButton != null)
            {
                declineButton.onClick.RemoveAllListeners();
                declineButton.onClick.AddListener(() =>
                {
                    controller?.DeclineAllPending();
                    Close();
                });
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
            GameEvents.OnContainerChanged += HandleBagChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnContainerChanged -= HandleBagChanged;
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "villager_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void HandleBagChanged(string containerId)
        {
            if (IsOpen && containerId == GameConstants.CONTAINER_BACKPACK) RefreshUI();
        }

        public async void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("villager_window", true);
            RefreshUI();
            if (controller != null) await controller.RefreshOrdersAsync();
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("villager_window", false);
        }

        private void Update()
        {
            if (FarmLife.HUD.FarmLifeWindowRouter.Instance != null) return;
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.V) && (PauseManager.Instance == null || !PauseManager.Instance.IsPaused)) Open();
        }

        public void RefreshUI()
        {
            if (controller == null || invoiceLinesParent == null) return;
            if (lineRowTemplate != null && lineRowTemplate.activeSelf) lineRowTemplate.SetActive(false);

            for (int i = invoiceLinesParent.childCount - 1; i >= 0; i--)
            {
                var c = invoiceLinesParent.GetChild(i).gameObject;
                if (lineRowTemplate != null && c == lineRowTemplate) continue;
                Destroy(c);
            }

            var pending = controller.GetPendingOrders();
            if (villagerTitleText != null)
            {
                string who = pending.Count > 0 ? pending[0].VillagerName : "Dan Lang";
                villagerTitleText.text = $"HOA DON THU MUA - {who.ToUpper()} ({pending.Count} mon)";
            }

            if (pending.Count == 0)
            {
                if (totalRewardText != null) totalRewardText.text = "Hien khong co hoa don nao dang cho.";
                if (acceptSellButton != null) acceptSellButton.interactable = false;
                if (declineButton != null) declineButton.interactable = false;
                return;
            }

            long totalCoins = 0;
            long totalXp = 0;
            for (int i = 0; i < pending.Count; i++)
            {
                var o = pending[i];
                totalCoins += o.RewardCoins;
                totalXp += o.RewardXP;

                int owned = inventoryController?.Backpack != null ? inventoryController.Backpack.CountTotal(o.RequestedItemCode) : 0;
                var def = inventoryController?.Service?.GetOrCreateDefinition(o.RequestedItemCode);
                string dispName = def != null ? def.DisplayName : ItemDefinition.GetDefaultVietnameseName(o.RequestedItemCode);

                GameObject row = lineRowTemplate != null
                    ? Instantiate(lineRowTemplate, invoiceLinesParent)
                    : new GameObject($"InvoiceLine_{i}", typeof(RectTransform), typeof(Image));
                if (lineRowTemplate == null) row.transform.SetParent(invoiceLinesParent, false);
                row.SetActive(true);

                var le = row.GetComponent<LayoutElement>();
                if (le == null) le = row.AddComponent<LayoutElement>();
                le.preferredHeight = 96f;
                le.minHeight = 90f;

                var itemImg = FindDeepChild(row.transform, "Item")?.GetComponent<Image>();
                if (itemImg != null)
                {
                    itemImg.sprite = def != null ? def.Icon : null;
                    itemImg.enabled = itemImg.sprite != null;
                }

                var infoTxt = FindDeepChild(row.transform, "ItemInform")?.GetComponent<TMP_Text>();
                if (infoTxt != null) infoTxt.text = dispName;

                var qtyNode = FindDeepChild(row.transform, "Qunatity");
                var qtyTxt = qtyNode != null ? (qtyNode.Find("Text (TMP)")?.GetComponent<TMP_Text>() ?? qtyNode.GetComponent<TMP_Text>()) : null;
                if (qtyTxt != null)
                {
                    qtyTxt.text = $"{o.RequestedAmount} ({owned})";
                    qtyTxt.color = owned >= o.RequestedAmount ? new Color(0.55f, 1f, 0.55f, 1f) : new Color(1f, 0.45f, 0.45f, 1f);
                }

                var totNode = FindDeepChild(row.transform, "Total");
                var totTxt = totNode != null ? (totNode.Find("Text (TMP)")?.GetComponent<TMP_Text>() ?? totNode.GetComponent<TMP_Text>()) : null;
                if (totTxt != null) totTxt.text = $"{o.RewardCoins}";
            }

            if (totalRewardText != null)
            {
                totalRewardText.text = $"Total Reward: {totalCoins:N0} Coins  (+{totalXp} XP)";
            }

            bool allSatisfied = controller.CanFulfillAllPending();
            if (acceptSellButton != null) acceptSellButton.interactable = allSatisfied;
            if (declineButton != null) declineButton.interactable = true;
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
