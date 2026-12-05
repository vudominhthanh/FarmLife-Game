using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Social
{
    /// <summary>
    /// Tabbed Social Hub UI: Friends List, Gift Box, Guild Panel, and World Chat.
    /// </summary>
    public class SocialHubUI : MonoBehaviour
    {
        [Header("Window Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private Transform contentListParent;
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private Button actionButton;
        [SerializeField] private Button tabFriendsButton;
        [SerializeField] private Button tabGiftsButton;
        [SerializeField] private Button tabGuildButton;
        [SerializeField] private Button tabChatButton;
        [SerializeField] private Button closeButton;

        private enum Tab { Friends, Gifts, Guild, Chat }
        private Tab activeTab = Tab.Friends;
        private SocialController controller;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(SocialController ctrl)
        {
            controller = ctrl;
            tabFriendsButton?.onClick.AddListener(() => { activeTab = Tab.Friends; RefreshUI(); });
            tabGiftsButton?.onClick.AddListener(() => { activeTab = Tab.Gifts; RefreshUI(); });
            tabGuildButton?.onClick.AddListener(() => { activeTab = Tab.Guild; RefreshUI(); });
            tabChatButton?.onClick.AddListener(() => { activeTab = Tab.Chat; RefreshUI(); });
            actionButton?.onClick.AddListener(OnClickPrimaryAction);
            closeButton?.onClick.AddListener(Close);
            Close();
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += HandleWindowToggled;
            GameEvents.OnSocialUpdated += RefreshIfOpen;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnSocialUpdated -= RefreshIfOpen;
        }

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "social_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void RefreshIfOpen() { if (IsOpen) RefreshUI(); }

        public async void Open()
        {
            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("social_window", true);
            if (controller?.Service != null) await controller.Service.RefreshAllSocialAsync();
            RefreshUI();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("social_window", false);
        }

        private async void OnClickPrimaryAction()
        {
            if (controller?.Service == null || inputField == null || string.IsNullOrWhiteSpace(inputField.text)) return;
            string text = inputField.text.Trim();
            inputField.text = string.Empty;

            switch (activeTab)
            {
                case Tab.Friends: await controller.Service.SendFriendRequestAsync(text); break;
                case Tab.Guild: await controller.Service.CreateGuildAsync(text, "FarmLife Guild"); break;
                case Tab.Chat: await controller.Service.SendChatMessageAsync("world", text); break;
            }
        }

        public void RefreshUI()
        {
            if (controller?.Service == null || contentListParent == null) return;
            EnsureListLayout();
            foreach (Transform c in contentListParent) Destroy(c.gameObject);

            var svc = controller.Service;
            if (activeTab == Tab.Friends)
            {
                foreach (var r in svc.PendingRequests)
                    AddRow($"[Chờ duyệt] {r.FriendPlayerId}", "Chấp nhận", async () => await svc.AcceptFriendAsync(r.FriendPlayerId));
                foreach (var f in svc.Friends)
                    AddRow($"Bạn bè: {f.FriendPlayerId} ({f.Status})");
            }
            else if (activeTab == Tab.Gifts)
            {
                foreach (var g in svc.IncomingGifts)
                    AddRow($"Quà từ {g.SenderId}: {g.ItemCode} x{g.Quantity} - {g.Message}",
                        g.Claimed ? "Đã nhận" : "Nhận", g.Claimed ? null : async () => await svc.ClaimGiftAsync(g.GiftId));
            }
            else if (activeTab == Tab.Guild)
            {
                if (svc.MyGuild != null)
                {
                    AddRow($"Bang: {svc.MyGuild.Name} (Lv.{svc.MyGuild.Level} | {svc.MyGuild.CurrentMemberCount}/{svc.MyGuild.MaxMembers})");
                    foreach (var m in svc.GuildMembers) AddRow($"- {m.PlayerId} [{m.Role}]");
                }
                else
                {
                    AddRow("Bạn chưa tham gia bang hội. Nhập tên bang để tạo mới!");
                }
            }
            else if (activeTab == Tab.Chat)
            {
                foreach (var m in svc.ChatMessages) AddRow($"[{m.Channel}] {m.SenderId}: {m.Content}");
            }

            if (contentListParent is RectTransform listRt)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
            }
        }

        private void EnsureListLayout()
        {
            if (contentListParent == null) return;
            var vlg = contentListParent.GetComponent<VerticalLayoutGroup>() ?? contentListParent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            if (contentListParent.GetComponent<ScrollRect>() == null && contentListParent.parent?.GetComponent<ScrollRect>() != null)
            {
                var csf = contentListParent.GetComponent<ContentSizeFitter>() ?? contentListParent.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
        }

        private void AddRow(string text, string btnLabel = null, System.Action onClick = null)
        {
            var cardGo = new GameObject("SocialRow", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            cardGo.transform.SetParent(contentListParent, false);

            var bg = cardGo.GetComponent<Image>();
            bg.color = new Color(0.20f, 0.14f, 0.09f, 0.82f);

            var hlg = cardGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            txtGo.transform.SetParent(cardGo.transform, false);
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.fontSize = 22f;
            txt.color = new Color(0.98f, 0.94f, 0.86f, 1f);
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            if (inputField != null && inputField.textComponent != null && inputField.textComponent.font != null)
            {
                txt.font = inputField.textComponent.font;
            }

            var txtLe = txtGo.GetComponent<LayoutElement>();
            txtLe.flexibleWidth = 1f;
            txtLe.minHeight = 32f;

            if (onClick != null && !string.IsNullOrEmpty(btnLabel))
            {
                var btnGo = new GameObject("ActionBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.transform.SetParent(cardGo.transform, false);
                btnGo.GetComponent<Image>().color = new Color(0.24f, 0.62f, 0.30f, 1f);
                var btnLe = btnGo.GetComponent<LayoutElement>();
                btnLe.minWidth = 104f;
                btnLe.preferredHeight = 38f;

                var btnTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                btnTxtGo.transform.SetParent(btnGo.transform, false);
                var bRt = btnTxtGo.GetComponent<RectTransform>();
                bRt.anchorMin = Vector2.zero;
                bRt.anchorMax = Vector2.one;
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;
                var bTxt = btnTxtGo.GetComponent<TextMeshProUGUI>();
                bTxt.text = btnLabel;
                bTxt.fontSize = 20f;
                bTxt.color = Color.white;
                bTxt.alignment = TextAlignmentOptions.Center;
                if (txt.font != null) bTxt.font = txt.font;

                btnGo.GetComponent<Button>().onClick.AddListener(() => onClick());
            }
        }
    }
}
