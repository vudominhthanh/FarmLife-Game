using System;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace FarmLife.Core.Network
{
    public class ApiResult<T>
    {
        public bool IsSuccess { get; private set; }
        public long StatusCode { get; private set; }
        public T Data { get; private set; }
        public ApiErrorResponse Error { get; private set; }
        public string RawError { get; private set; }
        public bool IsNetworkError { get; private set; }

        public string FriendlyErrorMessage
        {
            get
            {
                if (Error != null && !string.IsNullOrEmpty(Error.Message)) return Error.Message;
                if (!string.IsNullOrEmpty(RawError)) return RawError;
                return IsNetworkError ? "Không thể kết nối đến máy chủ Backend." : $"Lỗi hệ thống ({StatusCode})";
            }
        }

        public static ApiResult<T> Ok(long status, T data) => new()
        {
            IsSuccess = true,
            StatusCode = status,
            Data = data
        };

        public static ApiResult<T> Fail(long status, ApiErrorResponse err, string raw, bool networkErr = false) => new()
        {
            IsSuccess = false,
            StatusCode = status,
            Error = err,
            RawError = raw,
            IsNetworkError = networkErr
        };
    }

    /// <summary>
    /// HTTP REST Client wrapping UnityWebRequest with Bearer JWT & Idempotency-Key headers.
    /// </summary>
    public class ApiClient : MonoBehaviour
    {
        public static ApiClient Instance { get; private set; }

        [Header("Backend Configuration")]
        [SerializeField] private string baseUrl = ApiEndpoints.DefaultBaseUrl;
        [SerializeField] private int timeoutSeconds = 12;

        public string BaseUrl => baseUrl;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static ApiClient EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ApiClient");
            return go.AddComponent<ApiClient>();
        }

        public void SetBaseUrl(string url)
        {
            if (!string.IsNullOrEmpty(url)) baseUrl = url.TrimEnd('/');
        }

        public Task<ApiResult<TRes>> GetAsync<TRes>(string path, bool requireAuth = true)
        {
            return SendRequestAsync<object, TRes>("GET", path, null, requireAuth, null);
        }

        public Task<ApiResult<TRes>> PostAsync<TReq, TRes>(string path, TReq body, bool requireAuth = true, string idempotencyKey = null)
        {
            return SendRequestAsync<TReq, TRes>("POST", path, body, requireAuth, idempotencyKey ?? Guid.NewGuid().ToString());
        }

        public Task<ApiResult<TRes>> PutAsync<TReq, TRes>(string path, TReq body, bool requireAuth = true, string idempotencyKey = null)
        {
            return SendRequestAsync<TReq, TRes>("PUT", path, body, requireAuth, idempotencyKey ?? Guid.NewGuid().ToString());
        }

        public Task<ApiResult<bool>> DeleteAsync(string path, bool requireAuth = true, string idempotencyKey = null)
        {
            return SendRequestAsync<object, bool>("DELETE", path, null, requireAuth, idempotencyKey ?? Guid.NewGuid().ToString());
        }

        private async Task<ApiResult<TRes>> SendRequestAsync<TReq, TRes>(
            string method,
            string path,
            TReq body,
            bool requireAuth,
            string idempotencyKey)
        {
            string url = path.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? path
                : baseUrl.TrimEnd('/') + path;

            using var request = new UnityWebRequest(url, method);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = timeoutSeconds;

            if (body != null)
            {
                string json = JsonConvert.SerializeObject(body);
                byte[] payloadBytes = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(payloadBytes);
                request.SetRequestHeader("Content-Type", "application/json");
            }

            request.SetRequestHeader("Accept", "application/json");

            if (requireAuth && !string.IsNullOrEmpty(AuthManager.AccessToken))
            {
                request.SetRequestHeader("Authorization", $"Bearer {AuthManager.AccessToken}");
            }

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                request.SetRequestHeader("Idempotency-Key", idempotencyKey);
            }

            var op = request.SendWebRequest();
            while (!op.isDone)
            {
                await Task.Yield();
            }

            long code = request.responseCode;
            string responseText = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                Debug.LogWarning($"[ApiClient] Connection error ({method} {path}): {request.error}");
                return ApiResult<TRes>.Fail(code, null, request.error, networkErr: true);
            }

            if (code >= 200 && code < 300)
            {
                if (typeof(TRes) == typeof(bool) && string.IsNullOrWhiteSpace(responseText))
                {
                    return ApiResult<TRes>.Ok(code, (TRes)(object)true);
                }

                if (typeof(TRes) == typeof(string))
                {
                    return ApiResult<TRes>.Ok(code, (TRes)(object)responseText);
                }

                if (string.IsNullOrWhiteSpace(responseText))
                {
                    return ApiResult<TRes>.Ok(code, default);
                }

                try
                {
                    TRes parsed = JsonConvert.DeserializeObject<TRes>(responseText);
                    return ApiResult<TRes>.Ok(code, parsed);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ApiClient] JSON parse error ({method} {path}): {ex.Message}\nBody: {responseText}");
                    return ApiResult<TRes>.Fail(code, null, $"Invalid JSON response: {ex.Message}");
                }
            }

            ApiErrorResponse apiErr = null;
            if (!string.IsNullOrWhiteSpace(responseText))
            {
                try
                {
                    apiErr = JsonConvert.DeserializeObject<ApiErrorResponse>(responseText);
                }
                catch
                {
                    // Fallback to RawError
                }
            }

            if (code == 401 && requireAuth)
            {
                Debug.LogWarning($"[ApiClient] Unauthorized (401) on {path}");
            }
            else if (code >= 500)
            {
                Debug.LogError($"[ApiClient] Server error ({code}) on {path}: {apiErr?.Message ?? responseText}");
            }
            else if (code >= 400)
            {
                Debug.LogWarning($"[ApiClient] Client error ({code}) on {path}: {apiErr?.Message ?? responseText}");
            }

            return ApiResult<TRes>.Fail(code, apiErr, responseText);
        }
    }
}
