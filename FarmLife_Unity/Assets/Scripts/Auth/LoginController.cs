using System;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLife.Auth
{
    public class LoginController : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string gameSceneName = "Home";

        private bool isTransitioning;
        public bool IsTransitioning => isTransitioning;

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

            if (res.IsSuccess)
            {
                AuthManager.ClearSession();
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
            _ = LoadGameSceneAsync();
        }

        public async Task LoadGameSceneAsync()
        {
            if (isTransitioning || string.IsNullOrEmpty(gameSceneName)) return;
            isTransitioning = true;

            try
            {
                var loading = SessionLoadingScreen.EnsureExists();
                await loading.ShowAsync("Đang mở nông trại...", fadeInDuration: 0.18f);
                if (this == null || !Application.isPlaying) return;

                AsyncOperation op = SceneManager.LoadSceneAsync(gameSceneName);
                if (op != null)
                {
                    while (!op.isDone)
                    {
                        await Task.Yield();
                        if (!Application.isPlaying) return;
                    }
                }

                // Wait one frame for Home scene Start() / GameManager.Start() to take ownership
                await Task.Yield();
                if (!Application.isPlaying) return;

                if (GameManager.Instance == null && SessionLoadingScreen.Instance != null)
                {
                    await SessionLoadingScreen.Instance.FadeOutAndHideAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LoginController] Failed to load game scene '{gameSceneName}': {ex}");
                SessionLoadingScreen.Instance?.HideImmediate();
            }
            finally
            {
                if (this != null) isTransitioning = false;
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
