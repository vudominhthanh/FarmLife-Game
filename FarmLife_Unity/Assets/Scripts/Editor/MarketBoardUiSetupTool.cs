#if UNITY_EDITOR
using FarmLife.HUD;
using FarmLife.Trading;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmLife.Editor
{
    /// <summary>
    /// Dung san giao dien Market Board (cho nguoi choi) cho scene dang mo va gan
    /// cac tham chieu SerializeField cua MarketBoardUI.
    ///
    /// Cach dung:
    ///   1. Copy file nay vao Assets/Scripts/Editor/
    ///   2. Mo scene Home (hoac Farm), chon menu FarmLife > Setup Market Board UI
    ///   3. Bam Ctrl+S de luu scene
    ///   4. Play game, dang nhap online, bam nut "Cho" o goc tren ben phai
    ///      (tool tu tao nut nay va noi OnClick -> HUDController.OnClickOpenMarketBoard)
    ///
    /// Luu y quan trong: component MarketBoardUI nam tren GameObject cha luon active,
    /// con windowRoot la cua so con bi tat/bat. Neu gan component len chinh windowRoot
    /// thi khi Close() tat object, OnDisable se huy dang ky GameEvents va khong mo lai duoc.
    ///
    /// Chay lai menu nay nhieu lan la an toan: neu da co MarketBoardUI thi tool chi
    /// dien cac tham chieu con trong, khong xoa bo cuc ban da chinh tay.
    /// </summary>
    public static class MarketBoardUiSetupTool
    {
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color PanelColor = new Color(0.98f, 0.95f, 0.87f, 1f);
        private static readonly Color ListBgColor = new Color(1f, 1f, 1f, 0.65f);
        private static readonly Color TitleColor = new Color(0.32f, 0.20f, 0.08f, 1f);
        private static readonly Color ButtonColor = new Color(0.35f, 0.62f, 0.28f, 1f);
        private static readonly Color CloseButtonColor = new Color(0.78f, 0.30f, 0.24f, 1f);

        [MenuItem("FarmLife/Setup Market Board UI")]
        public static void SetupMarketBoardUi()
        {
            var canvas = FindMainCanvas();
            if (canvas == null)
            {
                Debug.LogError("[FarmLife MarketUI] Khong tim thay Canvas trong scene dang mo. Hay mo scene Home/Farm truoc.");
                return;
            }

            EnsureEventSystem();

            var existing = Object.FindAnyObjectByType<MarketBoardUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                RewireExisting(existing);
            }
            else
            {
                CreateMarketBoard(canvas.transform);
            }

            EnsureMarketOpenButton(canvas.transform);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[FarmLife MarketUI] Da setup Market Board UI. Bam Ctrl+S de luu scene, sau do Play va bam nut Market tren HUD.");
        }

        // ==================== TAO MOI ====================

        private static void CreateMarketBoard(Transform canvas)
        {
            // Object cha luon active, chi chua component MarketBoardUI.
            var root = new GameObject("MarketBoardUI", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            Stretch(root.GetComponent<RectTransform>());
            Undo.RegisterCreatedObjectUndo(root, "Setup Market Board UI");

            // Cua so that su, bi MarketBoardUI.Open()/Close() bat/tat.
            var window = CreatePanel(root.transform, "MarketBoardWindow", DimColor);
            Stretch(window.GetComponent<RectTransform>());

            var panel = CreatePanel(window.transform, "Panel", PanelColor);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(1100f, 640f);
            panelRect.anchoredPosition = Vector2.zero;

            var title = CreateText(panel.transform, "TitleText", "Chợ Nông Sản", 30f, TitleColor, TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -56f), new Vector2(-196f, -8f));

            var refreshButton = CreateButton(panel.transform, "RefreshButton", "Làm mới", ButtonColor);
            SetRect(refreshButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-196f, -52f), new Vector2(-76f, -12f));

            var closeButton = CreateButton(panel.transform, "CloseButton", "X", CloseButtonColor);
            SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64f, -52f), new Vector2(-20f, -12f));

            var tickerHeader = CreateText(panel.transform, "TickerHeader", "Giá thị trường (AI điều chỉnh)", 20f, TitleColor, TextAlignmentOptions.Left);
            SetRect(tickerHeader.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(24f, -96f), new Vector2(-12f, -64f));

            var listingHeader = CreateText(panel.transform, "ListingHeader", "Tin đăng của người chơi", 20f, TitleColor, TextAlignmentOptions.Left);
            SetRect(listingHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(12f, -96f), new Vector2(-24f, -64f));

            var tickerList = CreateScrollList(panel.transform, "TickerScroll", "TickerList",
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(24f, 84f), new Vector2(-12f, -104f));
            var listingList = CreateScrollList(panel.transform, "ListingScroll", "ListingList",
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(12f, 84f), new Vector2(-24f, -104f));

            var candleText = CreateText(panel.transform, "CandleSummaryText", "Chưa có dữ liệu nến giá.", 16f, TitleColor, TextAlignmentOptions.Left);
            SetRect(candleText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 44f), new Vector2(-24f, 74f));

            var hint = CreateText(panel.transform, "HintText",
                "Đăng nhập online để xem giá và tin đăng thật. Bấm Làm mới để tải lại từ máy chủ.",
                14f, TitleColor, TextAlignmentOptions.Left);
            SetRect(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 14f), new Vector2(-24f, 40f));

            var ui = root.AddComponent<MarketBoardUI>();
            WireFields(ui, window, tickerList, listingList, candleText, refreshButton, closeButton);

            // GameManager.Bind() cung se Close(), nhung tat san de scene sach khi sua.
            window.SetActive(false);
            Selection.activeGameObject = root;
        }


        // ==================== NUT MO CHO ====================

        /// <summary>
        /// Tao nut "Cho" tren Canvas va noi OnClick vao HUDController.OnClickOpenMarketBoard
        /// bang persistent listener (luu duoc trong scene). Neu da co nut thi chi noi lai
        /// khi chua co listener, khong tao trung.
        /// </summary>
        private static void EnsureMarketOpenButton(Transform canvas)
        {
            var hud = Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (hud == null)
            {
                Debug.LogWarning("[FarmLife MarketUI] Khong tim thay HUDController trong scene nen chua noi duoc nut mo cho. " +
                                 "Hay gan HUDController vao LevelBar roi chay lai menu nay.");
                return;
            }

            Button button = null;
            var existingButton = canvas.Find("MarketButton");
            if (existingButton != null) button = existingButton.GetComponent<Button>();

            if (button == null)
            {
                button = CreateButton(canvas, "MarketButton", "Chợ", ButtonColor);
                SetRect(button.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-180f, -150f), new Vector2(-24f, -104f));
                Undo.RegisterCreatedObjectUndo(button.gameObject, "Setup Market Board UI");

                // Dat nut truoc cua so cho trong hierarchy de cua so che nut khi dang mo.
                var board = Object.FindAnyObjectByType<MarketBoardUI>(FindObjectsInactive.Include);
                if (board != null && board.transform.parent == canvas)
                    button.transform.SetSiblingIndex(board.transform.GetSiblingIndex());
            }

            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == nameof(HUDController.OnClickOpenMarketBoard))
                    return; // Da noi roi.
            }

            UnityEventTools.AddPersistentListener(button.onClick, hud.OnClickOpenMarketBoard);
            EditorUtility.SetDirty(button);
            Debug.Log("[FarmLife MarketUI] Da tao/noi nut 'Cho' -> HUDController.OnClickOpenMarketBoard.");
        }

        // ==================== GAN LAI KHI DA CO ====================

        private static void RewireExisting(MarketBoardUI ui)
        {
            var so = new SerializedObject(ui);
            var windowProp = so.FindProperty("windowRoot");
            var window = windowProp.objectReferenceValue as GameObject;

            if (window == null)
            {
                var child = ui.transform.Find("MarketBoardWindow");
                if (child != null) window = child.gameObject;
            }

            if (window == null)
            {
                Debug.LogWarning("[FarmLife MarketUI] Da co MarketBoardUI nhung chua co windowRoot/MarketBoardWindow. " +
                                 "Hay xoa component cu roi chay lai menu de dung cua so moi, hoac gan windowRoot bang tay trong Inspector.");
                return;
            }

            Transform FindInWindow(string name)
            {
                foreach (var t in window.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
                return null;
            }

            void FillIfNull(string field, Object value)
            {
                var prop = so.FindProperty(field);
                if (prop != null && prop.objectReferenceValue == null && value != null)
                    prop.objectReferenceValue = value;
            }

            windowProp.objectReferenceValue = window;
            FillIfNull("tickerListParent", FindInWindow("TickerList"));
            FillIfNull("listingListParent", FindInWindow("ListingList"));

            var candle = FindInWindow("CandleSummaryText");
            FillIfNull("candleSummaryText", candle != null ? candle.GetComponent<TMP_Text>() : null);

            var refresh = FindInWindow("RefreshButton");
            FillIfNull("refreshButton", refresh != null ? refresh.GetComponent<Button>() : null);

            var close = FindInWindow("CloseButton");
            FillIfNull("closeButton", close != null ? close.GetComponent<Button>() : null);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            Debug.Log("[FarmLife MarketUI] Da co MarketBoardUI: chi dien cac tham chieu con trong, giu nguyen bo cuc hien tai.");
        }

        private static void WireFields(MarketBoardUI ui, GameObject window, Transform tickerList,
            Transform listingList, TMP_Text candleText, Button refreshButton, Button closeButton)
        {
            var so = new SerializedObject(ui);
            so.FindProperty("windowRoot").objectReferenceValue = window;
            so.FindProperty("tickerListParent").objectReferenceValue = tickerList;
            so.FindProperty("listingListParent").objectReferenceValue = listingList;
            so.FindProperty("candleSummaryText").objectReferenceValue = candleText;
            so.FindProperty("refreshButton").objectReferenceValue = refreshButton;
            so.FindProperty("closeButton").objectReferenceValue = closeButton;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
        }

        // ==================== HELPER DUNG UI ====================

        private static Canvas FindMainCanvas()
        {
            Canvas fallback = null;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.isRootCanvas)
                    return canvas;
                if (fallback == null && canvas.isRootCanvas) fallback = canvas;
            }
            return fallback;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Setup Market Board UI");
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string content,
            float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;

            var text = CreateText(go.transform, "Text", label, 17f, Color.white, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return go.GetComponent<Button>();
        }

        /// <summary>Tao ScrollRect + Viewport(Mask) + Content(VerticalLayoutGroup), tra ve Content.</summary>
        private static Transform CreateScrollList(Transform parent, string scrollName, string listName,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var scrollGo = CreatePanel(parent, scrollName, ListBgColor);
            SetRect(scrollGo.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

            var viewport = CreatePanel(scrollGo.transform, "Viewport", new Color(1f, 1f, 1f, 0.01f));
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject(listName, typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            return content.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        // offsetMin/offsetMax la khoang cach tu goc duoi-trai / tren-phai cua vung anchor,
        // dung truc tiep de tranh nham lan anchoredPosition khi anchor keo gian.
        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
#endif