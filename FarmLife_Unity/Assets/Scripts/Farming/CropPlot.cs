using FarmLife.Core;
using FarmLife.TimeSystem;
using UnityEngine;

namespace FarmLife.Farming
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class CropPlot : MonoBehaviour
    {
        [Header("Plot Identification")]
        [SerializeField] private string plotId = "farm_plot_01";
        [SerializeField] private string areaId = "farm_area_1";
        [SerializeField] private bool isGreenhouse = false;
        [SerializeField] private bool unlockedByDefault = true;

        [Header("Renderers")]
        [SerializeField] private SpriteRenderer soilRenderer;
        [SerializeField] private SpriteRenderer cropRenderer;

        [Header("Soil Sprites & Colors")]
        [SerializeField] private Sprite emptySoilSprite;
        [SerializeField] private Sprite tilledSoilSprite;
        [SerializeField] private Color drySoilColor = new Color(0.75f, 0.55f, 0.35f, 1f);
        [SerializeField] private Color wetSoilColor = new Color(0.40f, 0.25f, 0.15f, 1f);
        [SerializeField] private Color pendingTint = new Color(1f, 1f, 1f, 0.55f);

        private PlotState plotState;
        private FarmingController controller;

        public string PlotId => plotId;
        public string AreaId => areaId;
        public bool IsGreenhouse => isGreenhouse;
        public PlotState PlotState => plotState;

        private static Sprite fallbackEmptyMarkerSprite;
        private static Sprite fallbackTilledSoilSprite;

        private void Awake()
        {
            if (soilRenderer == null)
            {
                var soilChild = transform.Find("SoilVisual");
                if (soilChild != null) soilRenderer = soilChild.GetComponent<SpriteRenderer>();
                if (soilRenderer == null) soilRenderer = GetComponent<SpriteRenderer>();
                if (soilRenderer == null)
                {
                    var newSoil = new GameObject("SoilVisual");
                    newSoil.transform.SetParent(transform, false);
                    soilRenderer = newSoil.AddComponent<SpriteRenderer>();
                    soilRenderer.sortingOrder = 3;
                }
            }

            ApplyIdleSoilPreview();

            if (cropRenderer == null)
            {
                var child = transform.Find("CropVisual");
                GameObject visualGo = child != null ? child.gameObject : new GameObject("CropVisual");
                visualGo.transform.SetParent(transform, false);
                cropRenderer = visualGo.GetComponent<SpriteRenderer>();
                if (cropRenderer == null) cropRenderer = visualGo.AddComponent<SpriteRenderer>();
                cropRenderer.sortingOrder = soilRenderer != null ? soilRenderer.sortingOrder + 1 : 5;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying || soilRenderer == null) return;
            ApplyIdleSoilPreview();
        }
#endif

        private void ApplyIdleSoilPreview()
        {
            if (soilRenderer == null) return;
            if (emptySoilSprite != null)
            {
                soilRenderer.sprite = emptySoilSprite;
                soilRenderer.color = Color.white;
                FitChildRendererToTile(soilRenderer, 1.0f, Vector3.zero);
            }
            else if (soilRenderer.sprite == null || !HasTileSizedBounds(soilRenderer.sprite))
            {
                soilRenderer.sprite = GetOrCreateEmptyMarkerSprite();
                soilRenderer.color = new Color(0.55f, 0.38f, 0.22f, 0.35f);
                FitChildRendererToTile(soilRenderer, 1.0f, Vector3.zero);
            }
        }

        private static bool HasTileSizedBounds(Sprite sprite)
        {
            if (sprite == null) return false;
            var size = sprite.bounds.size;
            return size.x >= 0.7f && size.y >= 0.7f;
        }

        private static Sprite GetOrCreateEmptyMarkerSprite()
        {
            if (fallbackEmptyMarkerSprite != null) return fallbackEmptyMarkerSprite;
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[16 * 16];
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool onBorder = (x == 1 || x == 14) && (y >= 1 && y <= 14)
                                 || (y == 1 || y == 14) && (x >= 1 && x <= 14);
                    bool dashed = ((x + y) % 2 == 0) || (x <= 3 || x >= 12) && (y <= 3 || y >= 12);
                    cols[y * 16 + x] = (onBorder && dashed)
                        ? new Color(1f, 1f, 1f, 0.9f)
                        : Color.clear;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            fallbackEmptyMarkerSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            return fallbackEmptyMarkerSprite;
        }

        private static Sprite GetOrCreateTilledSoilSprite()
        {
            if (fallbackTilledSoilSprite != null) return fallbackTilledSoilSprite;
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[16 * 16];
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool inside = x >= 1 && x <= 14 && y >= 1 && y <= 14;
                    bool isCornerCut = (x == 1 || x == 14) && (y == 1 || y == 14);
                    if (!inside || isCornerCut)
                    {
                        cols[y * 16 + x] = Color.clear;
                        continue;
                    }
                    bool isFurrow = (y == 4 || y == 7 || y == 10 || y == 13);
                    bool isEdge = x == 1 || x == 14 || y == 1 || y == 14;
                    float v = isEdge ? 0.68f : (isFurrow ? 0.72f : 0.96f);
                    cols[y * 16 + x] = new Color(v, v, v, 0.95f);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            fallbackTilledSoilSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            return fallbackTilledSoilSprite;
        }

        public void InitializePlot(FarmingController ctrl, PlotState serverState = null)
        {
            controller = ctrl;
            plotState = serverState ?? plotState ?? new PlotState(plotId, areaId, unlockedByDefault, isGreenhouse);
            plotId = plotState.PlotId;
            UpdateVisuals();
        }

        public void SetServerPlotId(string serverPlotId)
        {
            if (!string.IsNullOrEmpty(serverPlotId)) plotId = serverPlotId;
        }

        public void UpdateVisuals()
        {
            if (plotState == null) return;

            if (soilRenderer != null)
            {
                if (plotState.SoilState == SoilState.Empty)
                {
                    if (emptySoilSprite != null && (soilRenderer.transform != transform || HasTileSizedBounds(emptySoilSprite)))
                    {
                        soilRenderer.sprite = emptySoilSprite;
                        soilRenderer.color = Color.white;
                    }
                    else
                    {
                        soilRenderer.sprite = GetOrCreateEmptyMarkerSprite();
                        soilRenderer.color = new Color(0.55f, 0.38f, 0.22f, 0.35f);
                    }
                    FitChildRendererToTile(soilRenderer, 1.0f, Vector3.zero);
                }
                else
                {
                    soilRenderer.sprite = (tilledSoilSprite != null && (soilRenderer.transform != transform || HasTileSizedBounds(tilledSoilSprite)))
                        ? tilledSoilSprite
                        : GetOrCreateTilledSoilSprite();
                    bool isWatered = plotState.SoilState == SoilState.Watered || (plotState.Crop != null && plotState.Crop.SoilMoisture > 0f);
                    soilRenderer.color = isWatered ? wetSoilColor : drySoilColor;
                    FitChildRendererToTile(soilRenderer, 0.98f, Vector3.zero);
                }
            }

            if (cropRenderer != null)
            {
                if (plotState.Crop != null && controller != null)
                {
                    var cropDef = controller.GetCropData(plotState.Crop.CropCode);
                    if (cropDef != null)
                    {
                        cropRenderer.gameObject.SetActive(true);
                        Season currentSeason = TimeController.Instance != null ? TimeController.Instance.CurrentSeason : Season.Spring;
                        cropRenderer.sprite = cropDef.GetSpriteForStage(
                            plotState.Crop.CurrentStage,
                            plotState.Crop.IsReady,
                            plotState.Crop.IsWithered,
                            currentSeason
                        );
                        cropRenderer.color = plotState.IsPendingServer ? pendingTint : Color.white;
                        FitCropRendererToTile(cropRenderer);
                        return;
                    }
                }
                cropRenderer.gameObject.SetActive(false);
            }
        }

        private void FitChildRendererToTile(SpriteRenderer sr, float targetWorldSize, Vector3 localOffset)
        {
            if (sr == null || sr.sprite == null || sr.transform == transform) return;
            var size = sr.sprite.bounds.size;
            float maxDim = Mathf.Max(size.x, size.y);
            if (maxDim > 0.001f && Mathf.Abs(maxDim - targetWorldSize) > 0.04f)
            {
                float scale = targetWorldSize / maxDim;
                sr.transform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                sr.transform.localScale = Vector3.one;
            }
            sr.transform.localPosition = localOffset;
        }

        private void FitCropRendererToTile(SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null || sr.transform == transform) return;
            var size = sr.sprite.bounds.size;
            float maxDim = Mathf.Max(size.x, size.y);
            if (maxDim > 0.001f && (maxDim < 0.55f || maxDim > 1.25f))
            {
                float scale = 0.85f / maxDim;
                sr.transform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                sr.transform.localScale = Vector3.one;
            }
            sr.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        }
    }
}
