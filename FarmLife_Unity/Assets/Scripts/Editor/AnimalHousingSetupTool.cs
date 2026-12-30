using FarmLife.Farming;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmLife.EditorTools
{
    public static class AnimalHousingSetupTool
    {
        [MenuItem("FarmLife/Setup Animal Housing")]
        public static void Setup()
        {
            SetupHouse("Chick_House", "chicken");
            SetupHouse("Cow_House", "cow");
            SetupWindow();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Animal housing setup done. Save scene with Ctrl+S.");
        }

        private static void SetupHouse(string houseName, string typeCode)
        {
            var house = GameObject.Find(houseName);
            if (house == null) { Debug.LogError($"Not found: {houseName}"); return; }
            var houseInteractable = house.GetComponent<AnimalHouseInteractable>() ?? house.AddComponent<AnimalHouseInteractable>();
            SetString(houseInteractable, "animalTypeCode", typeCode);
            var trough = house.transform.Find("feeding_trough");
            if (trough == null) { Debug.LogError($"Not found: {houseName}/feeding_trough"); return; }
            var troughInteractable = trough.GetComponent<AnimalTroughInteractable>() ?? trough.gameObject.AddComponent<AnimalTroughInteractable>();
            SetString(troughInteractable, "animalTypeCode", typeCode);
            var fill = trough.Find("FeedFill");
            if (fill == null)
            {
                var fillGo = new GameObject("FeedFill");
                fillGo.transform.SetParent(trough, false);
                fillGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                fillGo.transform.localScale = new Vector3(0.72f, 0.45f, 1f);
                var renderer = fillGo.AddComponent<SpriteRenderer>();
                var troughRenderer = trough.GetComponent<SpriteRenderer>();
                if (troughRenderer != null)
                {
                    renderer.sprite = troughRenderer.sprite;
                    renderer.sortingLayerID = troughRenderer.sortingLayerID;
                    renderer.sortingOrder = troughRenderer.sortingOrder + 1;
                }
                renderer.color = new Color(1f, 0.82f, 0.25f, 0.95f);
                fillGo.SetActive(false);
                fill = fillGo.transform;
            }
            SetObject(troughInteractable, "feedFill", fill.gameObject);
        }

        private static void SetupWindow()
        {
            var canvasGo = GameObject.Find("AnimalHousingCanvas");
            if (canvasGo == null)
            {
                canvasGo = new GameObject("AnimalHousingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
            }
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var window = canvasGo.transform.Find("AnimalBarnWindow");
            GameObject windowGo;
            if (window == null)
            {
                windowGo = new GameObject("AnimalBarnWindow", typeof(RectTransform), typeof(Image), typeof(AnimalBarnUI), typeof(AnimalBarnController));
                windowGo.transform.SetParent(canvasGo.transform, false);
                var rect = windowGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(560f, 640f);
                windowGo.GetComponent<Image>().color = new Color(0.12f, 0.1f, 0.08f, 0.94f);
            }
            else
            {
                windowGo = window.gameObject;
                if (windowGo.GetComponent<AnimalBarnUI>() == null) windowGo.AddComponent<AnimalBarnUI>();
                if (windowGo.GetComponent<AnimalBarnController>() == null) windowGo.AddComponent<AnimalBarnController>();
            }

            var title = EnsureText(windowGo.transform, "Title", new Vector2(0f, 270f), new Vector2(500f, 60f), 36f, "Chuồng gà");
            var info = EnsureText(windowGo.transform, "BuyInfo", new Vector2(0f, 205f), new Vector2(500f, 50f), 26f, "");
            var buy = EnsureButton(windowGo.transform, "BuyButton", new Vector2(0f, 130f), new Vector2(320f, 64f), "Mua con vật");
            var close = EnsureButton(windowGo.transform, "CloseButton", new Vector2(235f, 275f), new Vector2(56f, 56f), "X");
            var list = windowGo.transform.Find("AnimalList");
            if (list == null)
            {
                var listGo = new GameObject("AnimalList", typeof(RectTransform), typeof(VerticalLayoutGroup));
                listGo.transform.SetParent(windowGo.transform, false);
                var rect = listGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0f, -110f);
                rect.sizeDelta = new Vector2(500f, 360f);
                var layout = listGo.GetComponent<VerticalLayoutGroup>();
                layout.spacing = 8f;
                layout.childForceExpandHeight = false;
                list = listGo.transform;
            }
            var ui = windowGo.GetComponent<AnimalBarnUI>();
            SetObject(ui, "windowRoot", windowGo);
            SetObject(ui, "animalListParent", list);
            SetObject(ui, "closeButton", close);
            SetObject(ui, "titleText", title);
            SetObject(ui, "buyInfoText", info);
            SetObject(ui, "buyButton", buy);
            windowGo.SetActive(false);
        }

        private static TMP_Text EnsureText(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, string text)
        {
            var found = parent.Find(name);
            GameObject go;
            if (found == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(parent, false);
            }
            else go = found.gameObject;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = text;
            return tmp;
        }

        private static Button EnsureButton(Transform parent, string name, Vector2 pos, Vector2 size, string label)
        {
            var found = parent.Find(name);
            GameObject go;
            if (found == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                go.GetComponent<Image>().color = new Color(0.35f, 0.55f, 0.25f, 1f);
                EnsureText(go.transform, "Label", Vector2.zero, size, 26f, label);
            }
            else go = found.gameObject;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return go.GetComponent<Button>();
        }

        private static void SetString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObject(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}