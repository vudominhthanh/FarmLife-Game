using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Trading
{
    /// <summary>
    /// Global Market Board UI showing player listings and Q-Learning AI Price Tickers / OHLCV Candles.
    /// </summary>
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
            if (tradingService != null) await tradingService.FetchMarketSnapshotAsync();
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
                    var go = new GameObject($"Ticker_{t.ItemCode}");
                    go.transform.SetParent(tickerListParent, false);
                    var txt = go.AddComponent<TextMeshProUGUI>();
                    txt.text = $"{t.ItemCode}: {t.CurrentPrice}🪙 (Gốc: {t.BasePrice} | Cung: {t.SupplyVolume24h} / Cầu: {t.DemandVolume24h})";
                    txt.fontSize = 15;
                }
            }

            if (listingListParent != null)
            {
                foreach (Transform c in listingListParent) Destroy(c.gameObject);
                foreach (var l in tradingService.ActiveListings)
                {
                    var go = new GameObject($"Listing_{l.ListingId}");
                    go.transform.SetParent(listingListParent, false);
                    var txt = go.AddComponent<TextMeshProUGUI>();
                    txt.text = $"{l.ItemCode} x{l.RemainingQuantity} — {l.UnitPrice}🪙";
                    txt.fontSize = 15;
                }
            }

            if (candleSummaryText != null && tradingService.SelectedCandles.Count > 0)
            {
                var latest = tradingService.SelectedCandles[0];
                candleSummaryText.text = $"{latest.ItemCode} OHLCV: O:{latest.Open} H:{latest.High} L:{latest.Low} C:{latest.Close} Vol:{latest.Volume}";
            }
        }
    }
}
