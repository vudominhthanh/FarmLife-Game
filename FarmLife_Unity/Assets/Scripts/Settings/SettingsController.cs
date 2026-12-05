using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Player;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLife.Settings
{
    public class SettingsController : MonoBehaviour
    {
        public string Language { get; private set; } = "vi";
        public float MovementSpeedMultiplier { get; private set; } = 1.0f;
        public bool AutoSaveEnabled { get; private set; } = true;
        public bool ShowFpsEnabled { get; private set; } = false;
        public bool DarkModeEnabled { get; private set; } = false;
        public bool WeatherEffectsEnabled { get; private set; } = true;
        public string LastSavedLabel { get; private set; } = "Chưa lưu";

        private PlayerMovement playerMovement;

        private void Awake()
        {
            LoadLocalPrefs();
        }

        public void Bind(PlayerMovement movement) => playerMovement = movement;

        public void LoadLocalPrefs()
        {
            Language = PlayerPrefs.GetString("farmlife_lang", "vi");
            MovementSpeedMultiplier = PlayerPrefs.GetFloat("farmlife_speed_mult", 1.0f);
            AutoSaveEnabled = PlayerPrefs.GetInt("farmlife_autosave", 1) == 1;
            ShowFpsEnabled = PlayerPrefs.GetInt("farmlife_fps", 0) == 1;
            DarkModeEnabled = PlayerPrefs.GetInt("farmlife_darkmode", 0) == 1;
            WeatherEffectsEnabled = PlayerPrefs.GetInt("farmlife_weather_fx", 1) == 1;
            LastSavedLabel = PlayerPrefs.GetString("farmlife_last_save", "Chưa lưu");
        }

        public async Task LoadFromBackendAsync()
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;

            var res = await ApiClient.Instance.GetAsync<PlayerSettingsResponse>(ApiEndpoints.PlayerSettings(AuthManager.PlayerId));
            if (res.IsSuccess && res.Data != null)
            {
                if (!string.IsNullOrEmpty(res.Data.Language)) Language = res.Data.Language;
                AudioManager.Instance?.SetMusicVolume(res.Data.MusicVolume / 100f);
                AudioManager.Instance?.SetSfxVolume(res.Data.SfxVolume / 100f);
            }
        }

        public void ApplyMovementSpeed(float mult)
        {
            MovementSpeedMultiplier = mult;
            PlayerPrefs.SetFloat("farmlife_speed_mult", mult);
            playerMovement?.SetSpeedMultiplier(mult);
        }

        public void SetAutoSave(bool enabled) { AutoSaveEnabled = enabled; PlayerPrefs.SetInt("farmlife_autosave", enabled ? 1 : 0); }
        public void SetShowFps(bool enabled) { ShowFpsEnabled = enabled; PlayerPrefs.SetInt("farmlife_fps", enabled ? 1 : 0); }
        public void SetDarkMode(bool enabled) { DarkModeEnabled = enabled; PlayerPrefs.SetInt("farmlife_darkmode", enabled ? 1 : 0); }
        public void SetWeatherEffects(bool enabled) { WeatherEffectsEnabled = enabled; PlayerPrefs.SetInt("farmlife_weather_fx", enabled ? 1 : 0); }
        public void SetLanguage(string lang) { Language = lang; PlayerPrefs.SetString("farmlife_lang", lang); }

        public async Task SaveAllSettingsToBackendAsync()
        {
            PlayerPrefs.Save();
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;

            var req = new UpdateSettingsRequest
            {
                Language = Language,
                MusicVolume = (short)Mathf.RoundToInt((AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : 0.8f) * 100f),
                SfxVolume = (short)Mathf.RoundToInt((AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 1.0f) * 100f),
                Notifications = new JObject { ["weatherFx"] = WeatherEffectsEnabled },
                Privacy = new JObject { ["darkMode"] = DarkModeEnabled }
            };

            await ApiClient.Instance.PutAsync<UpdateSettingsRequest, PlayerSettingsResponse>(
                ApiEndpoints.PlayerSettings(AuthManager.PlayerId), req);
        }

        public void MarkSavedNow(string timestamp)
        {
            LastSavedLabel = timestamp;
            PlayerPrefs.SetString("farmlife_last_save", timestamp);
            PlayerPrefs.Save();
        }

        public async void LogoutToLoginScene()
        {
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null)
            {
                await ApiClient.Instance.PostAsync<object, object>(ApiEndpoints.AuthLogout, null);
            }
            StompClient.Instance?.ClearSubscriptions();
            StompClient.Instance?.Disconnect();
            AuthManager.ClearSession();
            SessionLoadingScreen.Instance?.HideImmediate();
            PauseManager.Instance?.ClearAllPauses();
            if (GameManager.Instance != null) Destroy(GameManager.Instance.gameObject);
            SceneManager.LoadScene("Login");
        }

        public void QuitGame()
        {
            PlayerPrefs.Save();
            Application.Quit();
        }
    }
}
