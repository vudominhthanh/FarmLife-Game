using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Core
{
    /// <summary>
    /// Full-screen white waiting overlay shown during Login -> Home transition and initial Backend sync.
    /// Locks gameplay/time via PauseManager while active and fades out smoothly once Home is ready.
    /// </summary>
    public class SessionLoadingScreen : MonoBehaviour
    {
        public static SessionLoadingScreen Instance { get; private set; }

        private const string PauseReason = "session_loading";

        private Canvas loadingCanvas;
        private GameObject overlayRoot;
        private CanvasGroup overlayGroup;
        private TMP_Text waitingText;
        private TMP_Text statusText;
        private GameObject errorActionGroup;
        private Button retryButton;
        private Button offlineButton;
        private Button backToLoginButton;

        private bool isShowing;
        private bool isErrorState;
        private int transitionVersion;
        private int dotCount;
        private float dotTimer;
        private float shownAtRealtime;

        private readonly Color waitingColor = new Color(0.16f, 0.16f, 0.20f, 1f);
        private readonly Color normalStatusColor = new Color(0.45f, 0.45f, 0.52f, 1f);
        private readonly Color errorStatusColor = new Color(0.75f, 0.18f, 0.18f, 1f);

        public bool IsShowing => isShowing;

        public static SessionLoadingScreen EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("SessionLoadingScreen");
            return go.AddComponent<SessionLoadingScreen>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureUi();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (PauseManager.Instance != null)
                {
                    PauseManager.Instance.SetPause(PauseReason, false);
                }
                Instance = null;
            }
        }

        private void Update()
        {
            if (!isShowing || isErrorState || waitingText == null) return;

            dotTimer += Time.unscaledDeltaTime;
            if (dotTimer >= 0.35f)
            {
                dotTimer = 0f;
                dotCount = (dotCount + 1) % 4;
                waitingText.text = "Waiting" + new string('.', dotCount);
            }
        }

        public void ShowImmediate(string statusMessage = "Đang tải dữ liệu người chơi...")
        {
            transitionVersion++;
            isShowing = true;
            isErrorState = false;
            dotCount = 3;
            dotTimer = 0f;
            shownAtRealtime = Time.unscaledTime;

            PauseManager.EnsureExists().SetPause(PauseReason, true);
            EnsureUi();

            overlayRoot.SetActive(true);
            errorActionGroup.SetActive(false);
            if (waitingText != null) waitingText.text = "Waiting...";
            SetStatus(statusMessage);

            overlayGroup.alpha = 1f;
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;
        }

        public async Task ShowAsync(string statusMessage = "Đang chuẩn bị nông trại...", float fadeInDuration = 0.18f)
        {
            int myVersion = ++transitionVersion;
            isShowing = true;
            isErrorState = false;
            dotCount = 0;
            dotTimer = 0f;

            PauseManager.EnsureExists().SetPause(PauseReason, true);
            EnsureUi();

            overlayRoot.SetActive(true);
            errorActionGroup.SetActive(false);
            if (waitingText != null) waitingText.text = "Waiting";
            SetStatus(statusMessage);

            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;

            if (fadeInDuration > 0f && overlayGroup.alpha < 0.99f)
            {
                float startAlpha = overlayGroup.alpha;
                float elapsed = 0f;
                while (elapsed < fadeInDuration)
                {
                    await Task.Yield();
                    if (this == null || !Application.isPlaying || myVersion != transitionVersion) return;

                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / fadeInDuration);
                    overlayGroup.alpha = Mathf.Lerp(startAlpha, 1f, t);
                }
            }

            if (this == null || !Application.isPlaying || myVersion != transitionVersion) return;
            overlayGroup.alpha = 1f;
            shownAtRealtime = Time.unscaledTime;
        }

        public void SetStatus(string message)
        {
            if (statusText == null) return;
            isErrorState = false;
            statusText.color = normalStatusColor;
            statusText.text = message ?? string.Empty;
        }

        public void ShowError(string message, Action onRetry, Action onOffline, Action onBackToLogin)
        {
            transitionVersion++;
            isShowing = true;
            isErrorState = true;

            PauseManager.EnsureExists().SetPause(PauseReason, true);
            EnsureUi();

            overlayRoot.SetActive(true);
            overlayGroup.alpha = 1f;
            overlayGroup.blocksRaycasts = true;
            overlayGroup.interactable = true;

            if (waitingText != null) waitingText.text = "Waiting";
            if (statusText != null)
            {
                statusText.color = errorStatusColor;
                statusText.text = string.IsNullOrEmpty(message)
                    ? "Không thể tải dữ liệu người chơi từ máy chủ."
                    : message;
            }

            errorActionGroup.SetActive(true);

            WireButton(retryButton, () =>
            {
                if (errorActionGroup != null) errorActionGroup.SetActive(false);
                isErrorState = false;
                dotCount = 0;
                dotTimer = 0f;
                if (waitingText != null) waitingText.text = "Waiting";
                SetStatus("Đang kết nối lại...");
                onRetry?.Invoke();
            });

            WireButton(offlineButton, () =>
            {
                if (errorActionGroup != null) errorActionGroup.SetActive(false);
                isErrorState = false;
                SetStatus("Đang chuyển sang chế độ Offline...");
                onOffline?.Invoke();
            });

            WireButton(backToLoginButton, () =>
            {
                if (errorActionGroup != null) errorActionGroup.SetActive(false);
                isErrorState = false;
                onBackToLogin?.Invoke();
            });
        }

        public async Task FadeOutAndHideAsync(float fadeOutDuration = 0.65f, float minDisplayDuration = 0.25f)
        {
            if (!isShowing && (overlayRoot == null || !overlayRoot.activeSelf))
            {
                if (PauseManager.Instance != null) PauseManager.Instance.SetPause(PauseReason, false);
                return;
            }

            int myVersion = ++transitionVersion;
            isErrorState = false;
            if (errorActionGroup != null) errorActionGroup.SetActive(false);

            float waitUntil = shownAtRealtime + Mathf.Max(0f, minDisplayDuration);
            while (Time.unscaledTime < waitUntil)
            {
                await Task.Yield();
                if (this == null || !Application.isPlaying || myVersion != transitionVersion) return;
            }

            // Allow one extra frame so Home UI & plots finish layout/rendering behind the white overlay
            await Task.Yield();
            if (this == null || !Application.isPlaying || myVersion != transitionVersion) return;

            if (fadeOutDuration > 0f && overlayGroup != null)
            {
                float startAlpha = overlayGroup.alpha;
                float elapsed = 0f;
                while (elapsed < fadeOutDuration)
                {
                    await Task.Yield();
                    if (this == null || !Application.isPlaying || myVersion != transitionVersion) return;

                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / fadeOutDuration);
                    overlayGroup.alpha = Mathf.SmoothStep(startAlpha, 0f, t);
                }
            }

            if (this == null || !Application.isPlaying || myVersion != transitionVersion) return;
            HideImmediate();
        }

        public void HideImmediate()
        {
            transitionVersion++;
            isShowing = false;
            isErrorState = false;

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.blocksRaycasts = false;
                overlayGroup.interactable = false;
            }
            if (errorActionGroup != null) errorActionGroup.SetActive(false);
            if (overlayRoot != null) overlayRoot.SetActive(false);

            if (PauseManager.Instance != null)
            {
                PauseManager.Instance.SetPause(PauseReason, false);
            }
        }

        private static void WireButton(Button btn, Action handler)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (handler != null) btn.onClick.AddListener(() => handler());
        }

        private void EnsureUi()
        {
            if (overlayRoot != null) return;

            loadingCanvas = GetComponent<Canvas>();
            if (loadingCanvas == null) loadingCanvas = gameObject.AddComponent<Canvas>();
            loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            loadingCanvas.sortingOrder = 9999;

            var scaler = GetComponent<CanvasScaler>() ?? gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            overlayRoot = new GameObject("OverlayRoot", typeof(RectTransform), typeof(CanvasGroup));
            overlayRoot.transform.SetParent(transform, false);
            var rootRt = overlayRoot.GetComponent<RectTransform>();
            StretchFull(rootRt);

            overlayGroup = overlayRoot.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;
            overlayGroup.blocksRaycasts = false;
            overlayGroup.interactable = false;

            // Full-screen white background
            var bgGo = new GameObject("WhiteBackdrop", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(overlayRoot.transform, false);
            StretchFull(bgGo.GetComponent<RectTransform>());
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            // Center container
            var centerGo = new GameObject("CenterContainer", typeof(RectTransform));
            centerGo.transform.SetParent(overlayRoot.transform, false);
            var centerRt = centerGo.GetComponent<RectTransform>();
            centerRt.anchorMin = new Vector2(0.5f, 0.5f);
            centerRt.anchorMax = new Vector2(0.5f, 0.5f);
            centerRt.pivot = new Vector2(0.5f, 0.5f);
            centerRt.anchoredPosition = Vector2.zero;
            centerRt.sizeDelta = new Vector2(860f, 340f);

            TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/pixelFont-7-8x14-sproutLands SDF");
            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset : pixelFont;

            // Centered "Waiting..." text
            var waitGo = new GameObject("WaitingText", typeof(RectTransform), typeof(TextMeshProUGUI));
            waitGo.transform.SetParent(centerGo.transform, false);
            var waitRt = waitGo.GetComponent<RectTransform>();
            waitRt.anchorMin = new Vector2(0.5f, 0.5f);
            waitRt.anchorMax = new Vector2(0.5f, 0.5f);
            waitRt.pivot = new Vector2(0.5f, 0.5f);
            waitRt.anchoredPosition = new Vector2(0f, 22f);
            waitRt.sizeDelta = new Vector2(780f, 96f);

            waitingText = waitGo.GetComponent<TextMeshProUGUI>();
            if (pixelFont != null) waitingText.font = pixelFont;
            waitingText.text = "Waiting...";
            waitingText.fontSize = 56f;
            waitingText.fontStyle = FontStyles.Bold;
            waitingText.alignment = TextAlignmentOptions.Center;
            waitingText.color = waitingColor;
            waitingText.raycastTarget = false;

            // Subtitle status text
            var statusGo = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusGo.transform.SetParent(centerGo.transform, false);
            var statusRt = statusGo.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0.5f, 0.5f);
            statusRt.anchorMax = new Vector2(0.5f, 0.5f);
            statusRt.pivot = new Vector2(0.5f, 0.5f);
            statusRt.anchoredPosition = new Vector2(0f, -42f);
            statusRt.sizeDelta = new Vector2(780f, 52f);

            statusText = statusGo.GetComponent<TextMeshProUGUI>();
            if (defaultFont != null) statusText.font = defaultFont;
            statusText.text = string.Empty;
            statusText.fontSize = 22f;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.textWrappingMode = TextWrappingModes.Normal;
            statusText.color = normalStatusColor;
            statusText.raycastTarget = false;

            // Error recovery actions (hidden unless critical sync fails)
            errorActionGroup = new GameObject("ErrorActionGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            errorActionGroup.transform.SetParent(centerGo.transform, false);
            var errRt = errorActionGroup.GetComponent<RectTransform>();
            errRt.anchorMin = new Vector2(0.5f, 0.5f);
            errRt.anchorMax = new Vector2(0.5f, 0.5f);
            errRt.pivot = new Vector2(0.5f, 0.5f);
            errRt.anchoredPosition = new Vector2(0f, -120f);
            errRt.sizeDelta = new Vector2(620f, 52f);

            var hlg = errorActionGroup.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            retryButton = CreateActionButton(errorActionGroup.transform, "RetryButton", "Thử lại", new Color(0.24f, 0.56f, 0.34f, 1f), defaultFont);
            offlineButton = CreateActionButton(errorActionGroup.transform, "OfflineButton", "Chơi Offline", new Color(0.58f, 0.44f, 0.24f, 1f), defaultFont);
            backToLoginButton = CreateActionButton(errorActionGroup.transform, "BackToLoginButton", "Về đăng nhập", new Color(0.42f, 0.44f, 0.48f, 1f), defaultFont);

            errorActionGroup.SetActive(false);
            overlayRoot.SetActive(false);
        }

        private static Button CreateActionButton(Transform parent, string name, string label, Color bgColor, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bgColor;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            StretchFull(txtGo.GetComponent<RectTransform>());

            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 20f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            return go.GetComponent<Button>();
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
