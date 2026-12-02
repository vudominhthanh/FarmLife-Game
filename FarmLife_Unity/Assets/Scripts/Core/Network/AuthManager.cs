using System;
using UnityEngine;

namespace FarmLife.Core.Network
{
    /// <summary>
    /// Manages JWT authentication state, PlayerId, FarmId, and persistent session storage.
    /// </summary>
    public static class AuthManager
    {
        private const string KeyAccessToken = "farmlife_access_token";
        private const string KeyRefreshToken = "farmlife_refresh_token";
        private const string KeyPlayerId = "farmlife_player_id";
        private const string KeyAccountId = "farmlife_account_id";
        private const string KeyUsername = "farmlife_username";
        private const string KeyDisplayName = "farmlife_display_name";
        private const string KeyFarmId = "farmlife_farm_id";
        private const string KeyOfflineMode = "farmlife_offline_mode";

        public static event Action OnAuthenticated;
        public static event Action OnLoggedOut;

        public static string AccessToken => PlayerPrefs.GetString(KeyAccessToken, string.Empty);
        public static string RefreshToken => PlayerPrefs.GetString(KeyRefreshToken, string.Empty);
        public static string PlayerId => PlayerPrefs.GetString(KeyPlayerId, string.Empty);
        public static string AccountId => PlayerPrefs.GetString(KeyAccountId, string.Empty);
        public static string Username => PlayerPrefs.GetString(KeyUsername, string.Empty);
        public static string DisplayName => PlayerPrefs.GetString(KeyDisplayName, "Nông Dân");
        public static string FarmId => PlayerPrefs.GetString(KeyFarmId, string.Empty);
        public static bool IsOfflineMode => PlayerPrefs.GetInt(KeyOfflineMode, 0) == 1;

        public static bool IsLoggedIn => !string.IsNullOrEmpty(AccessToken) && !string.IsNullOrEmpty(PlayerId);

        public static void SaveSession(AuthResponse response)
        {
            if (response == null || string.IsNullOrEmpty(response.AccessToken)) return;

            PlayerPrefs.SetString(KeyAccessToken, response.AccessToken);
            PlayerPrefs.SetString(KeyRefreshToken, response.RefreshToken ?? string.Empty);
            PlayerPrefs.SetInt(KeyOfflineMode, 0);

            if (response.Player != null)
            {
                PlayerPrefs.SetString(KeyPlayerId, response.Player.PlayerId ?? string.Empty);
                PlayerPrefs.SetString(KeyAccountId, response.Player.AccountId ?? string.Empty);
                PlayerPrefs.SetString(KeyUsername, response.Player.Username ?? string.Empty);
                PlayerPrefs.SetString(KeyDisplayName, string.IsNullOrEmpty(response.Player.DisplayName)
                    ? response.Player.Username
                    : response.Player.DisplayName);
            }

            PlayerPrefs.Save();
            OnAuthenticated?.Invoke();
        }

        public static void EnterOfflineGuestMode(string guestName = "Nông Dân")
        {
            PlayerPrefs.SetInt(KeyOfflineMode, 1);
            PlayerPrefs.SetString(KeyDisplayName, string.IsNullOrEmpty(guestName) ? "Nông Dân" : guestName);
            PlayerPrefs.Save();
        }

        public static void SetFarmId(string farmId)
        {
            if (!string.IsNullOrEmpty(farmId))
            {
                PlayerPrefs.SetString(KeyFarmId, farmId);
                PlayerPrefs.Save();
            }
        }

        public static void ClearSession()
        {
            PlayerPrefs.DeleteKey(KeyAccessToken);
            PlayerPrefs.DeleteKey(KeyRefreshToken);
            PlayerPrefs.DeleteKey(KeyPlayerId);
            PlayerPrefs.DeleteKey(KeyAccountId);
            PlayerPrefs.DeleteKey(KeyUsername);
            PlayerPrefs.DeleteKey(KeyFarmId);
            PlayerPrefs.SetInt(KeyOfflineMode, 0);
            PlayerPrefs.Save();
            OnLoggedOut?.Invoke();
        }
    }
}
