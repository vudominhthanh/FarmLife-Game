#if UNITY_EDITOR
using FarmLife.HUD;
using FarmLife.Inventory;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmLife.Editor
{
    public static class MailboxUiSetupTool
    {
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color PanelColor = new Color(0.98f, 0.95f, 0.87f, 1f);
        private static readonly Color ListBgColor = new Color(1f, 1f, 1f, 0.65f);
        private static readonly Color TitleColor = new Color(0.32f, 0.20f, 0.08f, 1f);
        private static readonly Color ButtonColor = new Color(0.35f, 0.62f, 0.28f, 1f);
        private static readonly Color CloseButtonColor = new Color(0.78f, 0.30f, 0.24f, 1f);

        [MenuItem("FarmLife/Setup Mailbox UI")]
        public static void SetupMailboxUi()
        {
            var canvas = FindMainCanvas();
            if (canvas == null)
            {
                Debug.LogError("[FarmLife MailboxUI] Khong tim thay Canvas trong scene dang mo. Hay mo scene Home truoc.");
                return;
            }

            EnsureEventSystem();

            var existing = Object.FindAnyObjectByType<MailboxUI>(FindObjectsInactive.Include);
            if (existing != null) RewireExisting(existing);
            else CreateMailbox(canvas.transform);

            EnsureMailboxOpenButton(canvas.transform);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[FarmLife MailboxUI] Da setup Mailbox UI. Bam Ctrl+S de luu scene, sau do Play va bam nut Thu.");
        }

        private static void CreateMailbox(Transform canvas)
        {
            var root = new GameObject("MailboxUI", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            Stretch(root.GetComponent<RectTransform>());
            Undo.RegisterCreatedObjectUndo(root, "Setup Mailbox UI");

            var window = CreatePanel(root.transform, "MailboxWindow", DimColor);
            Stretch(window.GetComponent<RectTransform>());

            var panel = CreatePanel(window.transform, "Panel", PanelColor);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(760f, 600f);
            panelRect.anchoredPosition = Vector2.zero;

            var title = CreateText(panel.transform, "TitleText", "H?p thý", 30f, TitleColor, TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -56f), new Vector2(-236f, -8f));

            var claimAllButton = CreateButton(panel.transform, "ClaimAllButton", "Nh?n t?t c?", ButtonColor);
            SetRect(claimAllButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-220f, -52f), new Vector2(-76f, -12f));

            var closeButton = CreateButton(panel.transform, "CloseButton", "X", CloseButtonColor);
            SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64f, -52f), new Vector2(-20f, -12f));

            var mailList = CreateScrollList(panel.transform, "MailScroll", "MailList",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 24f), new Vector2(-24f, -72f));

            var emptyText = CreateText(panel.transform, "EmptyText", "H?p thý tr?ng", 20f, TitleColor, TextAlignmentOptions.Center);
            SetRect(emptyText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(24f, -24f), new Vector2(-24f, 24f));

            var ui = root.AddComponent<MailboxUI>();
            WireFields(ui, window, mailList, claimAllButton, closeButton, emptyText);

            window.SetActive(false);
            Selection.activeGameObject = root;
        }

        private static void EnsureMailboxOpenButton(Transform canvas)
        {
            var hud = Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (hud == null)
            {
                Debug.LogWarning("[FarmLife MailboxUI] Khong tim thay HUDController trong scene nen chua noi duoc nut mo hop thu.");
                return;
            }

            Button button = null;
            var existingButton = canvas.Find("MailboxButton");
            if (existingButton != null) button = existingButton.GetComponent<Button>();

            if (button == null)
            {
                button = CreateButton(canvas, "MailboxButton", "Thý", ButtonColor);
                var rect = button.GetComponent<RectTransform>();
                var marketButton = canvas.Find("MarketButton");
                if (marketButton != null)
                {
                    var marketRect = marketButton.GetComponent<RectTransform>();
                    rect.anchorMin = marketRect.anchorMin;
                    rect.anchorMax = marketRect.anchorMax;
                    rect.pivot = marketRect.pivot;
                    rect.sizeDelta = marketRect.sizeDelta;
                    rect.anchoredPosition = marketRect.anchoredPosition + new Vector2(-(marketRect.sizeDelta.x + 12f), 0f);
                }
                else
                {
                    SetRect(rect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-180f, -206f), new Vector2(-24f, -160f));
                }
                Undo.RegisterCreatedObjectUndo(button.gameObject, "Setup Mailbox UI");

                var mailbox = Object.FindAnyObjectByType<MailboxUI>(FindObjectsInactive.Include);
                if (mailbox != null && mailbox.transform.parent == canvas)
                    button.transform.SetSiblingIndex(mailbox.transform.GetSiblingIndex());
            }

            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == nameof(HUDController.OnClickOpenMailbox))
                    return;
            }

            UnityEventTools.AddPersistentListener(button.onClick, hud.OnClickOpenMailbox);
            EditorUtility.SetDirty(button);
            Debug.Log("[FarmLife MailboxUI] Da tao/noi nut 'Thu' -> HUDController.OnClickOpenMailbox.");
        }

        private static void RewireExisting(MailboxUI ui)
        {
            ui.gameObject.SetActive(true);
            var so = new SerializedObject(ui);
            var windowProp = so.FindProperty("windowRoot");
            var window = windowProp.objectReferenceValue as GameObject;

            if (window == null)
            {
                var child = ui.transform.Find("MailboxWindow");
                if (child != null) window = child.gameObject;
            }

            if (window == null)
            {
                Debug.LogWarning("[FarmLife MailboxUI] Da co MailboxUI nhung chua co windowRoot/MailboxWindow.");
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
            FillIfNull("mailListParent", FindInWindow("MailList"));

            var claimAll = FindInWindow("ClaimAllButton");
            FillIfNull("claimAllButton", claimAll != null ? claimAll.GetComponent<Button>() : null);

            var close = FindInWindow("CloseButton");
            FillIfNull("closeButton", close != null ? close.GetComponent<Button>() : null);

            var empty = FindInWindow("EmptyText");
            FillIfNull("emptyText", empty != null ? empty.GetComponent<TMP_Text>() : null);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            Debug.Log("[FarmLife MailboxUI] Da co MailboxUI: chi dien cac tham chieu con trong.");
        }

        private static void WireFields(MailboxUI ui, GameObject window, Transform mailList,
            Button claimAllButton, Button closeButton, TMP_Text emptyText)
        {
            var so = new SerializedObject(ui);
            so.FindProperty("windowRoot").objectReferenceValue = window;
            so.FindProperty("mailListParent").objectReferenceValue = mailList;
            so.FindProperty("mailCardPrefab").objectReferenceValue = null;
            so.FindProperty("claimAllButton").objectReferenceValue = claimAllButton;
            so.FindProperty("closeButton").objectReferenceValue = closeButton;
            so.FindProperty("emptyText").objectReferenceValue = emptyText;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
        }

        private static Canvas FindMainCanvas()
        {
            Canvas fallback = null;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!canvas.isRootCanvas) continue;
                if (canvas.transform.parent != null && canvas.transform.parent.name == "UI_System")
                    return canvas;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && fallback == null)
                    fallback = canvas;
            }
            return fallback;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Setup Mailbox UI");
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