using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using FarmLife.Core.Network;
using FarmLife.Inventory;

namespace FarmLife.Trading
{   
    public class MarketBoardUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private Transform tickerListParent;
        [SerializeField] private Transform listingListParent;
        [SerializeField] private TMP_Text candleSummaryText;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button closeButton;

        private TradingService tradingService;
        private string selectedItemCode;
        private bool busy;
        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(TradingService service)
        {
            tradingService = service;
            if (refreshButton != null)
            {
                refreshButton.onClick.RemoveAllListeners();
                refreshButton.onClick.AddListener(async () => { if (tradingService != null) await tradingService.FetchMarketSnapshotAsync(); });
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
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnMarketUpdated -= RefreshIfOpen;
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "market_board_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void RefreshIfOpen() { if (IsOpen) RefreshUI(); }

        public async void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("market_board_window", true);
            if (tradingService != null)
            {
                await tradingService.FetchMarketSnapshotAsync();
                if (selectedItemCode == null && tradingService.Tickers.Count > 0)
                    selectedItemCode = tradingService.Tickers[0].ItemCode;
                if (selectedItemCode != null)
                    await tradingService.FetchCandlesAsync(selectedItemCode);
            }
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("market_board_window", false);
        }

        public void RefreshUI()
        {
            if (tradingService == null) return;

            if (tickerListParent != null)
            {
                foreach (Transform c in tickerListParent) Destroy(c.gameObject);
                foreach (var t in tradingService.Tickers)
                {
                    var ticker = t;
                    string arrow = ticker.Trend == "UP" ? "▲" : ticker.Trend == "DOWN" ? "▼" : "■";
                    int owned = InventoryController.Instance?.Backpack?.CountTotal(ticker.ItemCode) ?? 0;
                    string label = $"{ticker.ItemCode}: {ticker.CurrentPrice}🪙 {arrow} {ticker.LastPercentChange:+0.0;-0.0;0.0}% (Gốc: {ticker.BasePrice} | Cung kỳ này: {ticker.SupplyVolume24h} / Cầu kỳ này: {ticker.DemandVolume24h} | Có: {owned})";
                    MakeRow(tickerListParent, label,
                        owned > 0 && !busy ? "Đăng bán 1" : null,
                        async () =>
                        {
                            busy = true; RefreshUI();
                            await tradingService.CreateSellListingAsync(ticker.ItemCode, 1, ticker.CurrentPrice);
                            busy = false; RefreshUI();
                        },
                        "Nến",
                        async () =>
                        {
                            selectedItemCode = ticker.ItemCode;
                            await tradingService.FetchCandlesAsync(selectedItemCode);
                            RefreshUI();
                        });
                }
            }

            if (listingListParent != null)
            {
                foreach (Transform c in listingListParent) Destroy(c.gameObject);
                foreach (var l in tradingService.ActiveListings)
                {
                    var listing = l;
                    bool mine = listing.SellerId == AuthManager.PlayerId;
                    string label = $"{listing.ItemCode} x{listing.RemainingQuantity} — {listing.UnitPrice}🪙" + (mine ? " (của bạn)" : "");
                    MakeRow(listingListParent, label,
                        busy ? null : mine ? "Hủy tin" : "Mua 1",
                        async () =>
                        {
                            busy = true; RefreshUI();
                            if (mine) await tradingService.CancelListingAsync(listing.ListingId);
                            else await tradingService.BuyListingAsync(listing.ListingId, 1);
                            busy = false; RefreshUI();
                        },
                        null, null);
                }
            }

            if (candleSummaryText != null)
            {
                if (tradingService.SelectedCandles.Count > 0)
                {
                    var latest = tradingService.SelectedCandles[0];
                    double pct = latest.Open > 0 ? (double)(latest.Close - latest.Open) / latest.Open * 100.0 : 0.0;
                    var closes = new System.Collections.Generic.List<string>();
                    for (int i = System.Math.Min(5, tradingService.SelectedCandles.Count) - 1; i >= 0; i--)
                        closes.Add(tradingService.SelectedCandles[i].Close.ToString());
                    candleSummaryText.text = $"{latest.ItemCode} OHLCV: O:{latest.Open} H:{latest.High} L:{latest.Low} C:{latest.Close} ({pct:+0.0;-0.0;0.0}%) Vol kỳ:{latest.Volume} | Đóng gần nhất: {string.Join(" → ", closes)}";
                }
                else
                {
                    candleSummaryText.text = selectedItemCode != null ? $"{selectedItemCode}: chưa có nến, chờ kỳ tick đầu tiên." : "";
                }
            }
        }

        private void MakeRow(Transform parent, string label,
            string button1Text, System.Func<Task> button1Action,
            string button2Text, System.Func<Task> button2Action)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 30;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            txtGo.transform.SetParent(row.transform, false);
            txtGo.GetComponent<LayoutElement>().flexibleWidth = 1;
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 15;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.overflowMode = TextOverflowModes.Ellipsis;

            AddRowButton(row.transform, button1Text, button1Action);
            AddRowButton(row.transform, button2Text, button2Action);
        }

        private void AddRowButton(Transform parent, string text, System.Func<Task> action)
        {
            if (string.IsNullOrEmpty(text) || action == null) return;
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredWidth = 110;
            go.GetComponent<Image>().color = new Color(0.16f, 0.35f, 0.22f, 1f);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var rt = txtGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.fontSize = 14;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;

            go.GetComponent<Button>().onClick.AddListener(async () => await action());
        }
    }
}
