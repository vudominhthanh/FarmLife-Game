using FarmLife.Core;
using FarmLife.Core.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Settings
{
    /// <summary>
    /// Complete Settings panel bound to setting button & Setting_UI in Home.unity:
    /// Audio, Gameplay, Display, Save/Load Data, Info, Logout & Quit.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [Header("Trigger & Window Root")]
        [SerializeField] private Button openSettingsButton;
        [SerializeField] private GameObject windowRoot;

        [Header("1. Audio")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        [Header("2. Gameplay")]
        [SerializeField] private Slider speedSlider;
        [SerializeField] private Toggle autoSaveToggle;
        [SerializeField] private Toggle showFpsToggle;

        [Header("3. Display")]
        [SerializeField] private Toggle darkModeToggle;
        [SerializeField] private TMP_Dropdown languageDropdown;
        [SerializeField] private Toggle weatherEffectsToggle;

        [Header("4. Data Save / Load")]
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private TMP_Text lastSavedText;

        [Header("5. Info & Account")]
        [SerializeField] private TMP_Text playerIdText;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private Button logoutButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button closeButton;

        [Header("Optional FPS Overlay")]
        [SerializeField] private TMP_Text fpsCounterText;

        private SettingsController controller;
        private System.Action onSaveRequested;
        private System.Action onLoadRequested;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(SettingsController ctrl, System.Action onSave, System.Action onLoad)
        {
            controller = ctrl;
            onSaveRequested = onSave;
            onLoadRequested = onLoad;

            if (openSettingsButton != null)
            {
                openSettingsButton.onClick.RemoveAllListeners();
                openSettingsButton.onClick.AddListener(Toggle);
            }

            SetupControls();
            Close();
        }

        private void OnEnable() => GameEvents.OnWindowToggled += HandleWindowToggled;
        private void OnDisable() => GameEvents.OnWindowToggled -= HandleWindowToggled;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && IsOpen) Close();

            if (fpsCounterText != null && controller != null)
            {
                fpsCounterText.gameObject.SetActive(controller.ShowFpsEnabled);
                if (controller.ShowFpsEnabled && Time.unscaledDeltaTime > 0f)
                {
                    fpsCounterText.text = $"{Mathf.RoundToInt(1f / Time.unscaledDeltaTime)} FPS";
                }
            }
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "settings_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void SetupControls()
        {
            if (masterSlider != null)
            {
                masterSlider.value = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : 1f;
                masterSlider.onValueChanged.RemoveAllListeners();
                masterSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMasterVolume(v));
            }
            if (musicSlider != null)
            {
                musicSlider.value = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 0.8f;
                musicSlider.onValueChanged.RemoveAllListeners();
                musicSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
            }
            if (sfxSlider != null)
            {
                sfxSlider.value = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 1f;
                sfxSlider.onValueChanged.RemoveAllListeners();
                sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetSfxVolume(v));
            }

            if (controller != null)
            {
                if (speedSlider != null)
                {
                    speedSlider.minValue = 0.7f;
                    speedSlider.maxValue = 1.5f;
                    speedSlider.value = controller.MovementSpeedMultiplier;
                    speedSlider.onValueChanged.RemoveAllListeners();
                    speedSlider.onValueChanged.AddListener(v => controller.ApplyMovementSpeed(v));
                }
                if (autoSaveToggle != null)
                {
                    autoSaveToggle.isOn = controller.AutoSaveEnabled;
                    autoSaveToggle.onValueChanged.RemoveAllListeners();
                    autoSaveToggle.onValueChanged.AddListener(v => controller.SetAutoSave(v));
                }
                if (showFpsToggle != null)
                {
                    showFpsToggle.isOn = controller.ShowFpsEnabled;
                    showFpsToggle.onValueChanged.RemoveAllListeners();
                    showFpsToggle.onValueChanged.AddListener(v => controller.SetShowFps(v));
                }
                if (darkModeToggle != null)
                {
                    darkModeToggle.isOn = controller.DarkModeEnabled;
                    darkModeToggle.onValueChanged.RemoveAllListeners();
                    darkModeToggle.onValueChanged.AddListener(v => controller.SetDarkMode(v));
                }
                if (weatherEffectsToggle != null)
                {
                    weatherEffectsToggle.isOn = controller.WeatherEffectsEnabled;
                    weatherEffectsToggle.onValueChanged.RemoveAllListeners();
                    weatherEffectsToggle.onValueChanged.AddListener(v => controller.SetWeatherEffects(v));
                }
                if (languageDropdown != null)
                {
                    languageDropdown.value = controller.Language == "en" ? 1 : 0;
                    languageDropdown.onValueChanged.RemoveAllListeners();
                    languageDropdown.onValueChanged.AddListener(idx => controller.SetLanguage(idx == 1 ? "en" : "vi"));
                }
            }

            if (saveButton != null)
            {
                saveButton.onClick.RemoveAllListeners();
                saveButton.onClick.AddListener(async () =>
                {
                    onSaveRequested?.Invoke();
                    if (controller != null) await controller.SaveAllSettingsToBackendAsync();
                    RefreshInfo();
                });
            }
            if (loadButton != null)
            {
                loadButton.onClick.RemoveAllListeners();
                loadButton.onClick.AddListener(() => { onLoadRequested?.Invoke(); RefreshInfo(); });
            }
            if (logoutButton != null)
            {
                logoutButton.onClick.RemoveAllListeners();
                logoutButton.onClick.AddListener(() => controller?.LogoutToLoginScene());
            }
            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(() => controller?.QuitGame());
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }

        private void RefreshInfo()
        {
            if (playerIdText != null)
            {
                playerIdText.text = AuthManager.IsLoggedIn ? $"Player ID: {AuthManager.PlayerId}" : "Chế độ: Offline Guest";
            }
            if (versionText != null) versionText.text = "Phiên bản: v6.1.0";
            if (lastSavedText != null && controller != null) lastSavedText.text = $"Lưu gần nhất: {controller.LastSavedLabel}";
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("settings_window", true);
            RefreshInfo();
        }

        public async void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("settings_window", false);
            if (controller != null) await controller.SaveAllSettingsToBackendAsync();
        }
    }
}
