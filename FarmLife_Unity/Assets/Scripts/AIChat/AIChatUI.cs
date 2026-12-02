using FarmLife.Core;
using FarmLife.HUD;
using FarmLife.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.AIChat
{
    /// <summary>
    /// RAG Guide Chat UI bound to ChatBar in Home.unity with Right SideDrawer collapsible edge tab.
    /// </summary>
    public class AIChatUI : MonoBehaviour
    {
        [Header("Window Root & Side Drawer")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private SideDrawerPanel sideDrawer;

        [Header("Chat Elements")]
        [SerializeField] private Transform messageContainer;
        [SerializeField] private GameObject messageBubblePrefab;
        [SerializeField] private TMP_InputField queryInputField;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private ScrollRect scrollRect;

        [Header("Suggested Prompts")]
        [SerializeField] private Button promptSeasonButton;
        [SerializeField] private Button promptWindmillButton;
        [SerializeField] private Button promptSiloButton;

        private AIChatController controller;
        private PlayerProfile profile;
        private bool isBusy = false;

        public bool IsOpen => sideDrawer != null ? sideDrawer.IsOpen : (windowRoot != null && windowRoot.activeSelf);

        public void Bind(AIChatController ctrl, PlayerProfile p)
        {
            controller = ctrl;
            profile = p;
            if (sideDrawer == null) sideDrawer = GetComponent<SideDrawerPanel>();
            if (sideDrawer != null)
            {
                if (windowRoot != null && !windowRoot.activeSelf) windowRoot.SetActive(true);
                sideDrawer.InitializeIfNeeded();
            }

            if (sendButton != null)
            {
                sendButton.onClick.RemoveAllListeners();
                sendButton.onClick.AddListener(OnSendQuery);
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (queryInputField != null)
            {
                queryInputField.onSubmit.RemoveAllListeners();
                queryInputField.onSubmit.AddListener(_ => OnSendQuery());
                queryInputField.onSelect.RemoveAllListeners();
                queryInputField.onSelect.AddListener(_ => PauseManager.Instance?.SetPause("chat_input", true));
                queryInputField.onDeselect.RemoveAllListeners();
                queryInputField.onDeselect.AddListener(_ => PauseManager.Instance?.SetPause("chat_input", false));
            }

            BindPreset(promptSeasonButton, "Mùa này nên trồng cây gì tốt nhất?");
            BindPreset(promptWindmillButton, "Cối xay gió hoạt động như thế nào?");
            BindPreset(promptSiloButton, "Silo và Storage khác nhau ở điểm nào?");
            Close();
        }

        private void BindPreset(Button btn, string prompt)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (queryInputField != null) queryInputField.text = prompt;
                OnSendQuery();
            });
        }

        private void OnEnable() => GameEvents.OnWindowToggled += HandleWindowToggled;
        private void OnDisable() => GameEvents.OnWindowToggled -= HandleWindowToggled;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.C)
                && (queryInputField == null || !queryInputField.isFocused)
                && (PauseManager.Instance == null || !PauseManager.Instance.IsPaused)) Toggle();
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "chat_window")
            {
                if (open) Open();
                else Close();
            }
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (sideDrawer != null)
            {
                if (windowRoot != null && !windowRoot.activeSelf) windowRoot.SetActive(true);
                sideDrawer.Open();
            }
            else
            {
                if (windowRoot != null) windowRoot.SetActive(true);
                PauseManager.Instance?.SetPause("chat_window", true);
            }

            if (messageContainer != null && messageContainer.childCount == 0)
            {
                AddBubble("FarmLife AI", "Chao ban! Toi la Tro Ly RAG FarmLife. Ban can hoi gi ve mua vu, coi xay gio, Silo hay nhiem vu?", false);
            }
        }

        public void Close()
        {
            PauseManager.Instance?.SetPause("chat_input", false);
            if (sideDrawer != null)
            {
                if (windowRoot != null && !windowRoot.activeSelf) windowRoot.SetActive(true);
                sideDrawer.Close();
            }
            else
            {
                if (windowRoot != null) windowRoot.SetActive(false);
                PauseManager.Instance?.SetPause("chat_window", false);
            }
        }

        public async void OnSendQuery()
        {
            if (isBusy || controller == null || queryInputField == null || string.IsNullOrWhiteSpace(queryInputField.text)) return;

            string question = queryInputField.text.Trim();
            queryInputField.text = string.Empty;
            AddBubble(profile != null ? profile.PlayerName : "Bạn", question, true);

            isBusy = true;
            var res = await controller.AskAsync(question);
            isBusy = false;

            string reply = res != null ? res.Answer : "Không thể kết nối đến trợ lý AI.";
            if (res != null && res.CitedChunkTitles != null && res.CitedChunkTitles.Count > 0)
            {
                reply += $"\n<size=80%><i>Nguồn: {string.Join(", ", res.CitedChunkTitles)}</i></size>";
            }
            AddBubble("FarmLife AI", reply, false);

            Canvas.ForceUpdateCanvases();
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 0f;
        }

        private void AddBubble(string sender, string content, bool isUser)
        {
            if (messageContainer == null) return;
            GameObject go = messageBubblePrefab != null
                ? Instantiate(messageBubblePrefab, messageContainer)
                : new GameObject($"Bubble_{sender}");
            if (messageBubblePrefab == null) go.transform.SetParent(messageContainer, false);

            var txt = go.GetComponentInChildren<TMP_Text>() ?? go.AddComponent<TextMeshProUGUI>();
            txt.text = isUser ? $"<b>[Ban]:</b> {content}" : $"<b>[{sender}]:</b> {content}";
            txt.fontSize = 16;
        }
    }
}
