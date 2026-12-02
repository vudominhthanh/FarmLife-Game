using FarmLife.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FarmLife.TimeSystem
{
    public class DayNightLighting : MonoBehaviour
    {
        [Header("2D Light Target (Optional)")]
        [SerializeField] private Light2D globalLight2D;
        [SerializeField] private SpriteRenderer overlayRenderer;

        [Header("Lighting Gradients")]
        [SerializeField] private Color nightColor = new Color(0.12f, 0.15f, 0.35f, 0.65f);
        [SerializeField] private Color dawnColor = new Color(0.95f, 0.65f, 0.40f, 0.25f);
        [SerializeField] private Color dayColor = new Color(1.0f, 1.0f, 1.0f, 0.0f);
        [SerializeField] private Color duskColor = new Color(0.85f, 0.45f, 0.30f, 0.35f);

        private void OnEnable() => GameEvents.OnTimeAdvanced += HandleTimeAdvanced;
        private void OnDisable() => GameEvents.OnTimeAdvanced -= HandleTimeAdvanced;

        private void HandleTimeAdvanced(int minute, int hour, int day, Season season, int year, WeatherType weather)
        {
            Color targetColor = EvaluateDayColor(hour);
            if (weather == WeatherType.Rainy)
                targetColor = Color.Lerp(targetColor, new Color(0.35f, 0.4f, 0.5f, 0.4f), 0.35f);
            else if (weather == WeatherType.Stormy)
                targetColor = Color.Lerp(targetColor, new Color(0.2f, 0.2f, 0.3f, 0.6f), 0.5f);

            if (globalLight2D != null)
            {
                globalLight2D.color = new Color(targetColor.r, targetColor.g, targetColor.b, 1.0f);
                globalLight2D.intensity = Mathf.Clamp(1.0f - targetColor.a, 0.2f, 1.0f);
            }
            if (overlayRenderer != null) overlayRenderer.color = targetColor;
        }

        private Color EvaluateDayColor(int hour)
        {
            if (hour < 5) return nightColor;
            if (hour < 7) return Color.Lerp(nightColor, dawnColor, (hour - 5f) / 2f);
            if (hour < 9) return Color.Lerp(dawnColor, dayColor, (hour - 7f) / 2f);
            if (hour < 16) return dayColor;
            if (hour < 18) return Color.Lerp(dayColor, duskColor, (hour - 16f) / 2f);
            if (hour < 20) return Color.Lerp(duskColor, nightColor, (hour - 18f) / 2f);
            return nightColor;
        }
    }
}
