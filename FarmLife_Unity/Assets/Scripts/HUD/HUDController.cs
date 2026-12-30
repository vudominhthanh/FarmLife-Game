using FarmLife.Core;
using FarmLife.Progression;
using FarmLife.TimeSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.HUD
{
    /// <summary>
    /// Top HUD bound to LevelBar in Home.unity (Avatar, Name, Energy Bar, Level, XP%, Coins, Time, Weather).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Player & Level (LevelBar)")]
        [SerializeField] private Image avatarImage;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text xpPercentText;
        [SerializeField] private Slider xpSlider;

        [Header("Coins & Wallet")]
        [SerializeField] private TMP_Text coinsText;

        [Header("Energy Bar")]
        [SerializeField] private Slider energySlider;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private Image energyFillImage;
        [SerializeField] private Color normalEnergyColor = new Color(0.2f, 0.8f, 0.3f);
        [SerializeField] private Color lowEnergyColor = new Color(0.9f, 0.2f, 0.2f);

        [Header("Time & Weather")]
        [SerializeField] private TMP_Text timeClockText;
        [SerializeField] private TMP_Text dateText;
        [SerializeField] private TMP_Text weatherText;

        private PlayerProfile profile;
        private Wallet wallet;
        private TimeController timeController;

        public void Bind(PlayerProfile p, Wallet w, TimeController tCtrl)
        {
            profile = p;
            wallet = w;
            timeController = tCtrl;
            UpdateAll();
        }

        private void OnEnable()
        {
            GameEvents.OnSessionReady += UpdateAll;
            GameEvents.OnEnergyChanged += HandleEnergyChanged;
            GameEvents.OnPlayerLevelProgressChanged += HandleLevelProgressChanged;
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnTimeAdvanced += HandleTimeAdvanced;
        }

        private void OnDisable()
        {
            GameEvents.OnSessionReady -= UpdateAll;
            GameEvents.OnEnergyChanged -= HandleEnergyChanged;
            GameEvents.OnPlayerLevelProgressChanged -= HandleLevelProgressChanged;
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnTimeAdvanced -= HandleTimeAdvanced;
        }

        public void UpdateAll()
        {
            if (profile != null)
            {
                if (playerNameText != null) playerNameText.text = profile.PlayerName;
                HandleLevelProgressChanged(profile.Progression.Level, profile.Progression.CurrentXP, profile.Progression.RequiredXP);
                HandleEnergyChanged(profile.Energy.Current, profile.Energy.Max);
            }

            if (wallet != null) HandleCoinsChanged(wallet.TotalCoins, 0);

            if (timeController != null)
            {
                HandleTimeAdvanced(timeController.CurrentMinute, timeController.CurrentHour, timeController.CurrentDay,
                    timeController.CurrentSeason, timeController.CurrentYear, timeController.CurrentWeather);
            }
        }

        private void HandleEnergyChanged(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (energySlider != null) { energySlider.maxValue = max; energySlider.value = current; }
            if (energyText != null) energyText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
            if (energyFillImage != null)
            {
                if (energyFillImage.type == Image.Type.Simple && energyFillImage.sprite != null)
                {
                    energyFillImage.type = Image.Type.Filled;
                    energyFillImage.fillMethod = Image.FillMethod.Horizontal;
                }
                if (energyFillImage.type == Image.Type.Filled) energyFillImage.fillAmount = ratio;
                energyFillImage.color = current <= GameConstants.LOW_ENERGY_THRESHOLD ? lowEnergyColor : normalEnergyColor;
            }
        }

        private void HandleLevelProgressChanged(int level, long currentXp, long requiredXp)
        {
            float pct = requiredXp > 0 ? Mathf.Clamp01((float)currentXp / requiredXp) * 100f : 0f;
            if (levelText != null)
            {
                levelText.text = xpPercentText == null ? $"{level} ({pct:0}%)" : $"{level}";
            }
            if (xpPercentText != null) xpPercentText.text = $"{pct:0}% ({currentXp}/{requiredXp})";
            if (xpSlider != null) { xpSlider.maxValue = Mathf.Max(1, requiredXp); xpSlider.value = currentXp; }
        }

        private void HandleCoinsChanged(long totalCoins, long delta)
        {
            if (coinsText != null) coinsText.text = $"{totalCoins:N0}";
        }

        private void HandleTimeAdvanced(int minute, int hour, int day, Season season, int year, WeatherType weather)
        {
            if (timeClockText != null && timeController != null) timeClockText.text = timeController.GetFormattedTime();
            if (dateText != null && timeController != null) dateText.text = timeController.GetFormattedDate();
            if (weatherText != null)
            {
                weatherText.text = weather switch
                {
                    WeatherType.Rainy => "🌧️ Mưa",
                    WeatherType.Stormy => "⛈️ Bão",
                    WeatherType.Snow => "❄️ Tuyết",
                    WeatherType.Cloudy => "☁️ Nhiều mây",
                    _ => "☀️ Nắng"
                };
            }
        }

        // Quick Toolbar Openers
        public void OnClickOpenSettings() => GameEvents.TriggerWindowToggled("settings_window", true);
        public void OnClickOpenInventory() => GameEvents.TriggerWindowToggled("inventory_window", true);
        public void OnClickOpenChat() => GameEvents.TriggerWindowToggled("chat_window", true);
        public void OnClickOpenShop() => GameEvents.TriggerWindowToggled("merchant_window", true);
        public void OnClickOpenMarketBoard() => GameEvents.TriggerWindowToggled("market_board_window", true);
        public void OnClickOpenSocial() => GameEvents.TriggerWindowToggled("social_window", true);
        public void OnClickOpenMailbox() => GameEvents.TriggerWindowToggled("mailbox_window", true);
    }
}
