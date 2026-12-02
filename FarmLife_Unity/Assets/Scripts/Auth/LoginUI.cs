using FarmLife.Core.Network;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Auth
{
    /// <summary>
    /// Login & Register UI controller for Login.unity (supports PlayBtn quick-enter or full form).
    /// </summary>
    public class LoginUI : MonoBehaviour
    {
        [Header("Controller")]
        [SerializeField] private LoginController loginController;

        [Header("Entry & Multi-Panel Roots (Login.unity)")]
        [SerializeField] private Button playEntryButton;
        [SerializeField] private GameObject loginFormRoot;

        [Header("Login Panel")]
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button playOfflineButton;

        [Header("Register Panel (Optional Toggle)")]
        [SerializeField] private GameObject registerGroup;
        [SerializeField] private TMP_InputField regUsernameInput;
        [SerializeField] private TMP_InputField regPasswordInput;
        [SerializeField] private TMP_InputField emailInput;
        [SerializeField] private TMP_InputField displayNameInput;
        [SerializeField] private Button toggleRegisterButton;
        [SerializeField] private Button backToLoginButton;
        [SerializeField] private Button submitRegisterButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text versionText;

        private bool isRegisterMode = false;

        private void Awake()
        {
            if (loginController == null) loginController = GetComponent<LoginController>() ?? gameObject.AddComponent<LoginController>();
        }

        private void Start()
        {
            if (versionText != null) versionText.text = "FarmLife V6.1";
            if (loginFormRoot != null) loginFormRoot.SetActive(false);
            if (registerGroup != null) registerGroup.SetActive(false);

            if (playEntryButton != null)
            {
                playEntryButton.onClick.RemoveAllListeners();
                playEntryButton.onClick.AddListener(OnClickPlayEntry);
            }
            if (loginButton != null) { loginButton.onClick.RemoveAllListeners(); loginButton.onClick.AddListener(OnClickLogin); }
            if (playOfflineButton != null) { playOfflineButton.onClick.RemoveAllListeners(); playOfflineButton.onClick.AddListener(OnClickPlayOffline); }
            if (toggleRegisterButton != null) { toggleRegisterButton.onClick.RemoveAllListeners(); toggleRegisterButton.onClick.AddListener(() => ShowRegisterMode(true)); }
            if (backToLoginButton != null) { backToLoginButton.onClick.RemoveAllListeners(); backToLoginButton.onClick.AddListener(() => ShowRegisterMode(false)); }
            if (submitRegisterButton != null) { submitRegisterButton.onClick.RemoveAllListeners(); submitRegisterButton.onClick.AddListener(OnClickRegister); }

            if (AuthManager.IsLoggedIn)
            {
                SetStatus($"Chao mung tro lai, {AuthManager.DisplayName}! Nhan Play de vao nong trai.");
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (registerGroup != null && registerGroup.activeSelf)
                {
                    ShowRegisterMode(false);
                }
                else if (loginFormRoot != null && loginFormRoot.activeSelf && playEntryButton != null)
                {
                    loginFormRoot.SetActive(false);
                    playEntryButton.gameObject.SetActive(true);
                }
            }
        }

        private void OnClickPlayEntry()
        {
            if (loginFormRoot != null)
            {
                ShowRegisterMode(false);
                if (playEntryButton != null) playEntryButton.gameObject.SetActive(false);
            }
            else
            {
                OnClickLogin();
            }
        }

        private void ShowRegisterMode(bool register)
        {
            isRegisterMode = register;
            if (loginFormRoot != null) loginFormRoot.SetActive(!register);
            if (registerGroup != null) registerGroup.SetActive(register);
            SetStatus(register ? "Dien thong tin de tao tai khoan moi." : "Dang nhap tai khoan FarmLife.");
        }

        public async void OnClickLogin()
        {
            // Nếu scene Login chưa gắn InputField (chỉ mới có PlayBtn), thử tự vào nếu đã có session hoặc vào offline
            if (usernameInput == null || passwordInput == null)
            {
                if (AuthManager.IsLoggedIn)
                {
                    StompClient.EnsureExists().Connect();
                    loginController.LoadGameScene();
                }
                else
                {
                    loginController.EnterOfflineMode();
                }
                return;
            }

            string user = usernameInput.text;
            string pass = passwordInput.text;
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                SetStatus("Vui lòng nhập tên đăng nhập và mật khẩu.");
                return;
            }

            SetInteractable(false);
            SetStatus("Đang kết nối máy chủ...");

            var res = await loginController.LoginAsync(user, pass);
            if (res.IsSuccess)
            {
                SetStatus("Đăng nhập thành công! Đang tải nông trại...");
                loginController.LoadGameScene();
            }
            else
            {
                SetStatus(res.FriendlyErrorMessage);
                SetInteractable(true);
            }
        }

        public async void OnClickRegister()
        {
            var uField = regUsernameInput != null ? regUsernameInput : usernameInput;
            var pField = regPasswordInput != null ? regPasswordInput : passwordInput;
            if (uField == null || pField == null) return;

            string user = uField.text;
            string pass = pField.text;
            string email = emailInput != null ? emailInput.text : string.Empty;
            string disp = displayNameInput != null ? displayNameInput.text : user;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                SetStatus("Username và Mật khẩu không được để trống.");
                return;
            }

            SetInteractable(false);
            SetStatus("Đang khởi tạo tài khoản...");

            var res = await loginController.RegisterAsync(user, email, pass, disp);
            if (res.IsSuccess)
            {
                SetStatus("Đăng ký thành công! Đang vào nông trại...");
                loginController.LoadGameScene();
            }
            else
            {
                SetStatus(res.FriendlyErrorMessage);
                SetInteractable(true);
            }
        }

        public void OnClickPlayOffline()
        {
            if (loginButton == null && passwordInput != null && !string.IsNullOrWhiteSpace(passwordInput.text))
            {
                OnClickLogin();
                return;
            }
            string guest = usernameInput != null && !string.IsNullOrWhiteSpace(usernameInput.text)
                ? usernameInput.text.Trim()
                : "Nông Dân";
            loginController.EnterOfflineMode(guest);
        }

        private void SetInteractable(bool enabled)
        {
            if (loginButton != null) loginButton.interactable = enabled;
            if (submitRegisterButton != null) submitRegisterButton.interactable = enabled;
            if (playOfflineButton != null) playOfflineButton.interactable = enabled;
        }

        private void SetStatus(string msg)
        {
            if (statusText != null) statusText.text = msg;
        }
    }
}
