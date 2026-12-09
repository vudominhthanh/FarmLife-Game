#if UNITY_EDITOR
using System.IO;
using FarmLife.HUD;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Editor
{
    public static class XpRingSetupTool
    {
        private const string RingSpritePath = "Assets/Sprites/UI/XpRing.png";
        private static readonly Color FillColor = new Color(1f, 0.75f, 0.20f, 1f);       // vang XP
        private static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.35f);    // ranh vong tron

        [MenuItem("FarmLife/Setup XP Ring")]
        public static void SetupXpRing()
        {
            var hud = Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (hud == null)
            {
                Debug.LogError("[FarmLife XpRing] Khong tim thay HUDController trong scene dang mo. Hay mo scene Home truoc.");
                return;
            }

            var hudSo = new SerializedObject(hud);
            var levelText = hudSo.FindProperty("levelText")?.objectReferenceValue as Component;
            var percentText = hudSo.FindProperty("xpPercentText")?.objectReferenceValue as Component;
            var xpSlider = hudSo.FindProperty("xpSlider")?.objectReferenceValue as Component;

            var ringSprite = EnsureRingSprite();
            if (ringSprite == null)
            {
                Debug.LogError("[FarmLife XpRing] Khong tao duoc sprite vong tron tai " + RingSpritePath);
                return;
            }

            var badgeRect = FindLevelBadgeRect(levelText);
            var existing = Object.FindAnyObjectByType<XpRingUI>(FindObjectsInactive.Include);
            if (existing == null)
            {
                CreateRing(badgeRect, ringSprite);
            }
            else
            {
                // Ban truoc dat vong quanh avatar: chay lai se keo vong ve khung so level.
                PlaceRing(existing.gameObject, badgeRect);
                Debug.Log("[FarmLife XpRing] Da keo vong XP ve quanh khung so level.");
            }

            // An %XP dang chu va thanh slider cu, vong tron thay the chung.
            if (percentText != null) percentText.gameObject.SetActive(false);
            if (xpSlider != null) xpSlider.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[FarmLife XpRing] Da setup vong tron XP quanh khung so level. Bam Ctrl+S de luu scene, roi Play de xem.");
        }

        /// <summary>
        /// Tim khung tron nho chua so level: uu tien Image o cha/anh em cua levelText
        /// co tam gan levelText nhat; khong co thi dung chinh levelText.
        /// </summary>
        private static RectTransform FindLevelBadgeRect(Component levelText)
        {
            if (levelText == null) return null;
            var textRect = levelText.GetComponent<RectTransform>();
            if (textRect == null) return null;

            var textCenter = textRect.TransformPoint(textRect.rect.center);
            RectTransform best = null;
            float bestDistance = float.MaxValue;

            var parent = textRect.parent;
            if (parent != null)
            {
                foreach (var image in parent.GetComponentsInChildren<Image>(true))
                {
                    var rect = image.GetComponent<RectTransform>();
                    if (rect == null || rect == textRect) continue;
                    var size = rect.rect.size;
                    if (size.x < 16f || size.y < 16f || size.x > 180f || size.y > 180f) continue;
                    float distance = Vector3.Distance(rect.TransformPoint(rect.rect.center), textCenter);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = rect;
                    }
                }
            }

            // Chi nhan khung neu tam cua no gan so level; xa qua thi do la anh khac.
            return best != null && bestDistance < 40f ? best : textRect;
        }

        private static void CreateRing(RectTransform badgeRect, Sprite ringSprite)
        {
            Transform parent = badgeRect != null ? badgeRect.parent : null;
            if (parent == null)
            {
                var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
                parent = canvas != null ? canvas.transform : null;
                Debug.LogWarning("[FarmLife XpRing] HUDController chua gan levelText, vong tron se dat o goc tren trai Canvas. " +
                                 "Ban keo tha lai vi tri cho khop khung so level nhe.");
            }
            if (parent == null) return;

            var root = new GameObject("XpRing", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(root, "Setup XP Ring");
            PlaceRing(root, badgeRect);

            var background = CreateRingImage(root.transform, "RingBackground", ringSprite, BackgroundColor);
            var fill = CreateRingImage(root.transform, "RingFill", ringSprite, FillColor);
            fill.fillAmount = 0f;

            var ui = root.AddComponent<XpRingUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("ringFill").objectReferenceValue = fill;
            so.FindProperty("ringBackground").objectReferenceValue = background;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ui);
            Selection.activeGameObject = root;
        }

        /// <summary>Dat vong tron dong tam voi khung so level, lon hon khung mot chut.</summary>
        private static void PlaceRing(GameObject root, RectTransform badgeRect)
        {
            var rootRect = root.GetComponent<RectTransform>();
            if (badgeRect == null)
            {
                rootRect.anchorMin = new Vector2(0f, 1f);
                rootRect.anchorMax = new Vector2(0f, 1f);
                rootRect.pivot = new Vector2(0f, 1f);
                rootRect.anchoredPosition = new Vector2(16f, -16f);
                rootRect.sizeDelta = new Vector2(64f, 64f);
                return;
            }

            if (root.transform.parent != badgeRect.parent)
                root.transform.SetParent(badgeRect.parent, false);

            rootRect.anchorMin = badgeRect.anchorMin;
            rootRect.anchorMax = badgeRect.anchorMax;
            rootRect.pivot = badgeRect.pivot;
            rootRect.anchoredPosition = badgeRect.anchoredPosition;

            var size = badgeRect.rect.size;
            if (size.x <= 1f || size.y <= 1f) size = badgeRect.sizeDelta;
            if (size.x <= 1f || size.y <= 1f) size = new Vector2(44f, 44f);
            // Neu chi tim thay chu so (khong co khung anh) thi cong them nhieu hon.
            float padding = badgeRect.GetComponent<Image>() != null ? 10f : 30f;
            var diameter = Mathf.Max(Mathf.Max(size.x, size.y) + padding, 54f);
            rootRect.sizeDelta = new Vector2(diameter, diameter);

            // Ve tren khung so level; vong rong ruot nen so o giua van thay ro.
            root.transform.SetSiblingIndex(badgeRect.GetSiblingIndex() + 1);
            EditorUtility.SetDirty(root);
        }

        private static Image CreateRingImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;
            image.fillAmount = 1f;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Tao sprite vong tron rong ruot (trong suot o giua) neu chua co.</summary>
        private static Sprite EnsureRingSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
            if (existing != null) return existing;

            const int size = 256;
            const float outerRadius = 124f;
            const float innerRadius = 102f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2(size / 2f, size / 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    // Khu rang cua o hai mep vong tron.
                    float alpha = Mathf.Clamp01(outerRadius - distance + 0.5f)
                                * Mathf.Clamp01(distance - innerRadius + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(RingSpritePath));
            File.WriteAllBytes(RingSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(RingSpritePath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(RingSpritePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
        }
    }
}
#endif