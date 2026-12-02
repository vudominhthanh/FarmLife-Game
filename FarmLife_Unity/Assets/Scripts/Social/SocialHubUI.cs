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
            foreach (Transform c in contentListParent) Destroy(c.gameObject);

            var svc = controller.Service;
            if (activeTab == Tab.Friends)
            {
                foreach (var r in svc.PendingRequests)
                    AddRow($"[Chờ duyệt] {r.FriendPlayerId}", "Chấp nhận", async () => await svc.AcceptFriendAsync(r.FriendPlayerId));
                foreach (var f in svc.Friends)
                    AddRow($"👥 Bạn bè: {f.FriendPlayerId} ({f.Status})");
            }
            else if (activeTab == Tab.Gifts)
            {
                foreach (var g in svc.IncomingGifts)
                    AddRow($"🎁 Từ {g.SenderId}: {g.ItemCode} x{g.Quantity} - {g.Message}",
                        g.Claimed ? "Đã nhận" : "Nhận", g.Claimed ? null : async () => await svc.ClaimGiftAsync(g.GiftId));
            }
            else if (activeTab == Tab.Guild)
            {
                if (svc.MyGuild != null)
                {
                    AddRow($"🏰 Bang: {svc.MyGuild.Name} (Lv.{svc.MyGuild.Level} | {svc.MyGuild.CurrentMemberCount}/{svc.MyGuild.MaxMembers})");
                    foreach (var m in svc.GuildMembers) AddRow($"  - {m.PlayerId} [{m.Role}]");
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
        }

        private void AddRow(string text, string btnLabel = null, System.Action onClick = null)
        {
            var go = new GameObject("SocialRow");
            go.transform.SetParent(contentListParent, false);
            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.fontSize = 15;
            if (onClick != null && !string.IsNullOrEmpty(btnLabel))
            {
                var btn = go.AddComponent<Button>();
                btn.onClick.AddListener(() => onClick());
            }
        }
    }
}
