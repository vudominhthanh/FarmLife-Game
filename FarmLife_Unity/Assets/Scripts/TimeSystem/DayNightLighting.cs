using FarmLife.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace FarmLife.TimeSystem
{
    public class DayNightLighting : MonoBehaviour
    {
        [Header("Screen Overlay (Recommended for 2D Tilemaps)")]
        [SerializeField] private Graphic overlayGraphic;

        [Header("2D Light / World Sprite Target (Optional)")]
        [SerializeField] private Light2D globalLight2D;
        [SerializeField] private SpriteRenderer overlayRenderer;

        [Header("Lighting Gradients")]
        [SerializeField] private Color nightColor = new Color(0.05f, 0.08f, 0.24f, 0.62f);
        [SerializeField] private Color dawnColor = new Color(0.95f, 0.62f, 0.38f, 0.20f);
        [SerializeField] private Color dayColor = new Color(1.0f, 1.0f, 1.0f, 0.0f);
        [SerializeField] private Color duskColor = new Color(0.92f, 0.44f, 0.20f, 0.32f);

        [Header("Transition")]
        [SerializeField] private float transitionSpeed = 3.0f;
        [SerializeField] private bool applyWeatherTint = false;

        private Color currentColor = new Color(1f, 1f, 1f, 0f);
        private Color targetColor = new Color(1f, 1f, 1f, 0f);

        private void Awake()
        {
            EnsureOverlayTarget();
        }

        private void OnEnable()
        {
            GameEvents.OnTimeAdvanced += HandleTimeAdvanced;
            SyncImmediateFromClock();
        }

        private void Start()
        {
            SyncImmediateFromClock();
        }

        private void OnDisable()
        {
            GameEvents.OnTimeAdvanced -= HandleTimeAdvanced;
        }

        private void Update()
        {
            if (overlayGraphic == null && overlayRenderer == null && globalLight2D == null) return;
            if (currentColor != targetColor)
            {
                currentColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * transitionSpeed);
                if (Vector4.Distance((Vector4)currentColor, (Vector4)targetColor) < 0.002f)
                {
                    currentColor = targetColor;
                }
                ApplyColor(currentColor);
            }
        }

        private void EnsureOverlayTarget()
        {
            if (overlayGraphic == null)
            {
                overlayGraphic = GetComponentInChildren<Graphic>(true);
            }
            if (overlayGraphic != null)
            {
                overlayGraphic.raycastTarget = false;
                return;
            }
            if (overlayRenderer != null || globalLight2D != null) return;

            var canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;

            var imgGo = new GameObject("TintOverlay", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(transform, false);
            var rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = imgGo.GetComponent<Image>();
            img.color = dayColor;
            img.raycastTarget = false;
            overlayGraphic = img;
        }

        private void SyncImmediateFromClock()
        {
            if (TimeController.Instance == null) return;
            targetColor = ComputeTargetColor(TimeController.Instance.CurrentMinute, TimeController.Instance.CurrentWeather);
            currentColor = targetColor;
            ApplyColor(currentColor);
        }

        private void HandleTimeAdvanced(int minute, int hour, int day, Season season, int year, WeatherType weather)
        {
            targetColor = ComputeTargetColor(minute, weather);
        }

        private Color ComputeTargetColor(int minuteOfDay, WeatherType weather)
        {
            int wrapped = ((minuteOfDay % GameConstants.GAME_MINUTES_PER_DAY) + GameConstants.GAME_MINUTES_PER_DAY) % GameConstants.GAME_MINUTES_PER_DAY;
            float hourFloat = wrapped / (float)GameConstants.GAME_MINUTES_PER_HOUR;

            Color result = EvaluateDayColor(hourFloat);
            if (applyWeatherTint)
            {
                if (weather == WeatherType.Rainy)
                    result = Color.Lerp(result, new Color(0.35f, 0.4f, 0.5f, 0.4f), 0.35f);
                else if (weather == WeatherType.Stormy)
                    result = Color.Lerp(result, new Color(0.2f, 0.2f, 0.3f, 0.6f), 0.5f);
            }
            return result;
        }

        private void ApplyColor(Color c)
        {
            if (overlayGraphic != null) overlayGraphic.color = c;
            if (overlayRenderer != null) overlayRenderer.color = c;
            if (globalLight2D != null)
            {
                globalLight2D.color = new Color(c.r, c.g, c.b, 1.0f);
                globalLight2D.intensity = Mathf.Clamp(1.0f - c.a, 0.25f, 1.0f);
            }
        }

        private Color EvaluateDayColor(float hour)
        {
            if (hour < 4.5f) return nightColor;
            if (hour < 5.5f) return Color.Lerp(nightColor, dawnColor, (hour - 4.5f) / 1.0f);
            if (hour < 7.0f) return Color.Lerp(dawnColor, dayColor, (hour - 5.5f) / 1.5f);
            if (hour < 16.5f) return dayColor;
            if (hour < 18.5f) return Color.Lerp(dayColor, duskColor, (hour - 16.5f) / 2.0f);
            if (hour < 20.0f) return Color.Lerp(duskColor, nightColor, (hour - 18.5f) / 1.5f);
            return nightColor;
        }
    }
}
