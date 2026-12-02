using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Inventory
{
    /// <summary>
    /// UI for claiming overflow items and system gifts (/api/v1/mailbox).
    /// </summary>
    public class MailboxUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private Transform mailListParent;
        [SerializeField] private GameObject mailCardPrefab;
        [SerializeField] private Button claimAllButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text emptyText;

        private InventoryService inventoryService;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(InventoryService service)
        {
            inventoryService = service;
            if (claimAllButton != null)
            {
                claimAllButton.onClick.RemoveAllListeners();
                claimAllButton.onClick.AddListener(async () =>
                {
                    if (inventoryService != null) await inventoryService.ClaimAllMailboxAsync();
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
            GameEvents.OnMailboxUpdated += RefreshUI;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnMailboxUpdated -= RefreshUI;
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "mailbox_window")
            {
                if (open) Open();
                else Close();
            }
        }

        public async void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("mailbox_window", true);
            if (inventoryService != null) await inventoryService.FetchMailboxAsync();
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("mailbox_window", false);
        }

        public void RefreshUI()
        {
            if (inventoryService == null || mailListParent == null) return;

            foreach (Transform child in mailListParent) Destroy(child.gameObject);

            var items = inventoryService.MailboxItems;
            if (emptyText != null) emptyText.gameObject.SetActive(items.Count == 0);

            for (int i = 0; i < items.Count; i++)
            {
                var mail = items[i];
                GameObject card = mailCardPrefab != null
                    ? Instantiate(mailCardPrefab, mailListParent)
                    : CreateDefaultMailRow(mail.ItemCode, mail.Quantity, mail.SourceType);

                if (mailCardPrefab == null) card.transform.SetParent(mailListParent, false);

                var btn = card.GetComponentInChildren<Button>();
                if (btn != null)
                {
                    string mailId = mail.MailItemId;
                    btn.onClick.AddListener(async () => await inventoryService.ClaimMailItemAsync(mailId));
                }
            }
        }

        private GameObject CreateDefaultMailRow(string itemCode, int qty, string source)
        {
            var go = new GameObject($"Mail_{itemCode}");
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = $"[{source}] {itemCode} x{qty}";
            txt.fontSize = 18;
            return go;
        }
    }
}
