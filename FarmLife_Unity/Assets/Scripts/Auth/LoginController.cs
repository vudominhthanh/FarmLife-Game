using System;
using System.Threading.Tasks;
using FarmLife.Core.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLife.Auth
{
    public class LoginController : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string gameSceneName = "Home";

        public async Task<ApiResult<AuthResponse>> LoginAsync(string usernameOrEmail, string password)
        {
            ApiClient.EnsureExists();
            var req = new LoginRequest
            {
                UsernameOrEmail = usernameOrEmail?.Trim(),
                Password = password,
                DeviceId = SystemInfo.deviceUniqueIdentifier,
                Platform = GetPlatformString()
            };

            var res = await ApiClient.Instance.PostAsync<LoginRequest, AuthResponse>(
                ApiEndpoints.AuthLogin, req, requireAuth: false);

            if (res.IsSuccess && res.Data != null)
            {
                AuthManager.SaveSession(res.Data);
                StompClient.EnsureExists().Connect();
            }

            return res;
        }

        public async Task<ApiResult<AuthResponse>> RegisterAsync(string username, string email, string password, string displayName)
        {
            ApiClient.EnsureExists();
            var req = new RegisterRequest
            {
                Username = username?.Trim(),
                Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                Password = password,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? username?.Trim() : displayName.Trim(),
                Region = "sea",
                Language = "vi",
                DeviceId = SystemInfo.deviceUniqueIdentifier,
                Platform = GetPlatformString()
            };

            var res = await ApiClient.Instance.PostAsync<RegisterRequest, AuthResponse>(
                ApiEndpoints.AuthRegister, req, requireAuth: false);

            if (res.IsSuccess && res.Data != null)
            {
                AuthManager.SaveSession(res.Data);
                StompClient.EnsureExists().Connect();
            }

            return res;
        }

        public void EnterOfflineMode(string guestName = "Nông Dân")
        {
            AuthManager.EnterOfflineGuestMode(guestName);
            LoadGameScene();
        }

        public void LoadGameScene()
        {
            if (!string.IsNullOrEmpty(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
        }

        private string GetPlatformString()
        {
#if UNITY_ANDROID
            return "android";
#elif UNITY_IOS
            return "ios";
#elif UNITY_WEBGL
            return "web";
#else
            return "pc";
#endif
        }
    }
}
