#if UNITY_EDITOR
using FarmLife.TimeSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Editor
{
    /// <summary>
    /// Gan he thong thoi tiet thoi gian thuc + hieu ung scene vao scene dang mo.
    /// Cach dung: mo scene Home (hoac Farm), chon FarmLife > Setup Weather System,
    /// bam Ctrl+S, roi Play. Chay lai nhieu lan khong tao trung.
    /// </summary>
    public static class WeatherSetupTool
    {
        [MenuItem("FarmLife/Setup Weather System")]
        public static void SetupWeatherSystem()
        {
            var canvas = FindMainCanvas();
            if (canvas == null)
            {
                Debug.LogError("[FarmLife Weather] Khong tim thay Canvas trong scene dang mo. Hay mo scene Home/Farm truoc.");
                return;
            }

            var system = Object.FindAnyObjectByType<WeatherController>(FindObjectsInactive.Include);
            GameObject root;
            if (system == null)
            {
                root = new GameObject("WeatherSystem");
                Undo.RegisterCreatedObjectUndo(root, "Setup Weather System");
                root.AddComponent<WeatherController>();
            }
            else
            {
                root = system.gameObject;
            }

            var effects = root.GetComponent<WeatherSceneEffects>();
            if (effects == null) effects = root.AddComponent<WeatherSceneEffects>();

            // Lop phu toi nam sau HUD (chi lam toi the gioi game), chop nam tren cung.
            var dim = EnsureOverlay(canvas.transform, "WeatherDimOverlay", new Color(0.10f, 0.14f, 0.22f, 0f), first: true);
            var lightning = EnsureOverlay(canvas.transform, "WeatherLightningOverlay", new Color(1f, 1f, 1f, 0f), first: false);

            var so = new SerializedObject(effects);
            so.FindProperty("dimOverlay").objectReferenceValue = dim;
            so.FindProperty("lightningOverlay").objectReferenceValue = lightning;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(effects);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            Debug.Log("[FarmLife Weather] Da setup thoi tiet thoi gian thuc + hieu ung mua/tuyet/bao/chop. " +
                      "Bam Ctrl+S de luu scene. Muon test ngay: Play, chon WeatherSystem, chuot phai WeatherController > Test Weather.");
        }

        private static Image EnsureOverlay(Transform canvas, string name, Color color, bool first)
        {
            var existing = canvas.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(canvas, false);
                Undo.RegisterCreatedObjectUndo(go, "Setup Weather System");
            }

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            if (first) go.transform.SetAsFirstSibling();
            else go.transform.SetAsLastSibling();
            return image;
        }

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
    }
}
#endif
