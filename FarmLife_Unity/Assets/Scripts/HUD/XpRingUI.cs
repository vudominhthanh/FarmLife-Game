using FarmLife.Core;
using FarmLife.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.HUD
{
    public class XpRingUI : MonoBehaviour
    {
        [Header("Ring")]
        [SerializeField] private Image ringFill;
        [SerializeField] private Image ringBackground;

        [Header("Optional Text")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text percentText;

        [Header("Animation")]
        [SerializeField] private float fillSpeed = 1.5f;

        private float targetFill;
        private float displayedFill;

        private void Awake()
        {
            ConfigureRing(ringFill);
            ConfigureRing(ringBackground);
            if (ringBackground != null) ringBackground.fillAmount = 1f;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerLevelProgressChanged += HandleLevelProgressChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerLevelProgressChanged -= HandleLevelProgressChanged;
        }

        private void Start()
        {
            var levelController = FindAnyObjectByType<PlayerLevelController>();
            var progression = levelController != null ? levelController.Profile?.Progression : null;
            if (progression != null)
                SetProgress(progression.Level, progression.CurrentXP, progression.RequiredXP, snap: true);
        }

        private void Update()
        {
            if (ringFill == null) return;
            if (Mathf.Approximately(displayedFill, targetFill)) return;

            displayedFill = Mathf.MoveTowards(displayedFill, targetFill, fillSpeed * Time.unscaledDeltaTime);
            ringFill.fillAmount = displayedFill;
        }

        private void HandleLevelProgressChanged(int level, long currentXp, long requiredXp)
        {
            SetProgress(level, currentXp, requiredXp, snap: false);
        }

        public void SetProgress(int level, long currentXp, long requiredXp, bool snap)
        {
            targetFill = requiredXp > 0 ? Mathf.Clamp01((float)currentXp / requiredXp) : 0f;

            if (snap || targetFill < displayedFill - 0.5f)
            {
                displayedFill = targetFill;
                if (ringFill != null) ringFill.fillAmount = displayedFill;
            }

            if (levelText != null) levelText.text = $"Lv.{level}";
            if (percentText != null) percentText.text = $"{targetFill * 100f:0}%";
        }

        private static void ConfigureRing(Image image)
        {
            if (image == null) return;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;
            image.raycastTarget = false;
        }
    }
}