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
        private bool layoutConfigured = false;
        private bool bound;

        public bool IsOpen => sideDrawer != null ? sideDrawer.IsOpen : (windowRoot != null && windowRoot.activeSelf);

        public void Bind(AIChatController ctrl, PlayerProfile p)
        {
            controller = ctrl;
            profile = p;
            if (bound) return;
            bound = true;
            if (sideDrawer == null) sideDrawer = GetComponent<SideDrawerPanel>();
            if (sideDrawer != null)
            {
                if (windowRoot != null && !windowRoot.activeSelf) windowRoot.SetActive(true);
                sideDrawer.InitializeIfNeeded();
            }

            EnsureChatLayout();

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
            EnsureChatLayout();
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
                AddBubble("FarmLife AI", "Chào bạn! Tôi là Trợ Lý RAG FarmLife. Bạn cần hỏi gì về mùa vụ, cối xay gió, Silo hay nhiệm vụ?", false);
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

            AddBubble("FarmLife AI", reply, false);
        }

        private void EnsureChatLayout()
        {
            if (queryInputField != null)
            {
                if (queryInputField.textComponent != null && queryInputField.textComponent.fontSize < 22f)
                    queryInputField.textComponent.fontSize = 22f;
                if (queryInputField.placeholder is TMP_Text ph && ph.fontSize < 22f)
                    ph.fontSize = 22f;
            }

            if (layoutConfigured || messageContainer == null) return;
            layoutConfigured = true;

            if (messageContainer is RectTransform mcRt)
            {
                if (scrollRect == null)
                {
                    scrollRect = messageContainer.GetComponentInParent<ScrollRect>();
                }
                if (scrollRect == null && mcRt.parent != null)
                {
                    var vpGo = new GameObject("ChatScrollViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
                    vpGo.transform.SetParent(mcRt.parent, false);
                    var vpRt = vpGo.GetComponent<RectTransform>();
                    vpRt.anchorMin = mcRt.anchorMin;
                    vpRt.anchorMax = mcRt.anchorMax;
                    vpRt.pivot = mcRt.pivot;
                    vpRt.anchoredPosition = mcRt.anchoredPosition;
                    vpRt.sizeDelta = mcRt.sizeDelta;
                    vpGo.transform.SetSiblingIndex(mcRt.GetSiblingIndex());

                    vpGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

                    mcRt.SetParent(vpRt, false);
                    mcRt.anchorMin = new Vector2(0f, 1f);
                    mcRt.anchorMax = new Vector2(1f, 1f);
                    mcRt.pivot = new Vector2(0.5f, 1f);
                    mcRt.anchoredPosition = Vector2.zero;
                    mcRt.sizeDelta = Vector2.zero;

                    scrollRect = vpGo.GetComponent<ScrollRect>();
                    scrollRect.viewport = vpRt;
                    scrollRect.content = mcRt;
                    scrollRect.horizontal = false;
                    scrollRect.vertical = true;
                    scrollRect.scrollSensitivity = 30f;
                }

                var csf = messageContainer.GetComponent<ContentSizeFitter>() ?? messageContainer.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            var vlg = messageContainer.GetComponent<VerticalLayoutGroup>() ?? messageContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        private TMP_FontAsset ResolveChatFont()
        {
            if (queryInputField != null && queryInputField.textComponent != null && queryInputField.textComponent.font != null)
                return queryInputField.textComponent.font;
            if (windowRoot != null)
            {
                var anyTmp = windowRoot.GetComponentInChildren<TMP_Text>(true);
                if (anyTmp != null) return anyTmp.font;
            }
            return null;
        }

        private void AddBubble(string sender, string content, bool isUser)
        {
            if (messageContainer == null) return;
            EnsureChatLayout();
            var font = ResolveChatFont();

            if (messageBubblePrefab != null)
            {
                GameObject go = Instantiate(messageBubblePrefab, messageContainer);
                go.name = $"Bubble_{sender}";
                var txt = go.GetComponentInChildren<TMP_Text>() ?? go.AddComponent<TextMeshProUGUI>();
                txt.text = isUser ? $"<b>[Bạn]:</b> {content}" : $"<b>[{sender}]:</b> {content}";
                txt.fontSize = 23f;
                txt.textWrappingMode = TextWrappingModes.Normal;
                if (font != null) txt.font = font;
                ScrollToBottom();
                return;
            }

            // Outer aligned wrapper so player messages indent cleanly from left and AI bubbles from right
            var rowGo = new GameObject($"Bubble_{sender}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(messageContainer, false);
            var rowHlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            rowHlg.padding = new RectOffset(isUser ? 44 : 4, isUser ? 4 : 44, 0, 0);
            rowHlg.childAlignment = isUser ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = true;
            rowHlg.childForceExpandHeight = false;

            var cardGo = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            cardGo.transform.SetParent(rowGo.transform, false);
            cardGo.GetComponent<Image>().color = isUser
                ? new Color(0.22f, 0.39f, 0.22f, 0.92f)
                : new Color(0.19f, 0.13f, 0.09f, 0.92f);

            var cardVlg = cardGo.GetComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(14, 14, 10, 10);
            cardVlg.childAlignment = TextAnchor.UpperLeft;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(cardGo.transform, false);
            var txtComp = txtGo.GetComponent<TextMeshProUGUI>();
            txtComp.text = isUser
                ? $"<b><color=#C8E6C9>[Bạn]:</color></b> {content}"
                : $"<b><color=#FFE082>[{sender}]:</color></b> {content}";
            txtComp.fontSize = 23f;
            txtComp.color = new Color(0.99f, 0.96f, 0.90f, 1f);
            txtComp.textWrappingMode = TextWrappingModes.Normal;
            txtComp.richText = true;
            txtComp.alignment = TextAlignmentOptions.TopLeft;
            if (font != null) txtComp.font = font;

            ScrollToBottom();
        }

        private void ScrollToBottom()
        {
            if (messageContainer is RectTransform mcRt)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(mcRt);
            }
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
