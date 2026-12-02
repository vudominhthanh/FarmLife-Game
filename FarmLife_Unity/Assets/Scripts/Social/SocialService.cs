using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.Social
{
    /// <summary>
    /// Handles Friends, Gifts, Guilds, and Multiplayer Chat APIs (/api/v1/friends, /gifts, /guilds, /chats).
    /// </summary>
    public class SocialService : MonoBehaviour
    {
        public List<FriendResponse> Friends { get; private set; } = new();
        public List<FriendResponse> PendingRequests { get; private set; } = new();
        public List<GiftResponse> IncomingGifts { get; private set; } = new();
        public GuildResponse MyGuild { get; private set; }
        public List<GuildMemberResponse> GuildMembers { get; private set; } = new();
        public List<ChatMessageResponse> ChatMessages { get; private set; } = new();

        public async Task RefreshAllSocialAsync(string chatChannel = "world")
        {
            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode || ApiClient.Instance == null) return;

            var friendsTask = ApiClient.Instance.GetAsync<List<FriendResponse>>(ApiEndpoints.Friends);
            var reqTask = ApiClient.Instance.GetAsync<List<FriendResponse>>(ApiEndpoints.FriendRequests);
            var giftsTask = ApiClient.Instance.GetAsync<List<GiftResponse>>(ApiEndpoints.GiftsIncoming);
            var guildTask = ApiClient.Instance.GetAsync<GuildResponse>(ApiEndpoints.GuildMe);
            var chatTask = ApiClient.Instance.GetAsync<List<ChatMessageResponse>>(ApiEndpoints.ChatsChannel(chatChannel));

            await Task.WhenAll(friendsTask, reqTask, giftsTask, guildTask, chatTask);

            if (friendsTask.Result.IsSuccess && friendsTask.Result.Data != null) Friends = friendsTask.Result.Data;
            if (reqTask.Result.IsSuccess && reqTask.Result.Data != null) PendingRequests = reqTask.Result.Data;
            if (giftsTask.Result.IsSuccess && giftsTask.Result.Data != null) IncomingGifts = giftsTask.Result.Data;
            MyGuild = guildTask.Result.IsSuccess ? guildTask.Result.Data : null;
            if (chatTask.Result.IsSuccess && chatTask.Result.Data != null) ChatMessages = chatTask.Result.Data;

            if (MyGuild != null)
            {
                var memRes = await ApiClient.Instance.GetAsync<List<GuildMemberResponse>>(ApiEndpoints.GuildMembers(MyGuild.GuildId));
                if (memRes.IsSuccess && memRes.Data != null) GuildMembers = memRes.Data;
            }

            GameEvents.TriggerSocialUpdated();
        }

        public async Task<bool> SendFriendRequestAsync(string targetPlayerId)
        {
            if (ApiClient.Instance == null) return false;
            var res = await ApiClient.Instance.PostAsync<FriendRequestDto, FriendResponse>(
                ApiEndpoints.FriendSendRequest, new FriendRequestDto { TargetPlayerId = targetPlayerId });
            if (res.IsSuccess)
            {
                GameEvents.TriggerNotification("Bạn bè", "Đã gửi lời mời kết bạn!");
                await RefreshAllSocialAsync();
                return true;
            }
            GameEvents.TriggerNotification("Lỗi kết bạn", res.FriendlyErrorMessage);
            return false;
        }

        public async Task<bool> AcceptFriendAsync(string friendId)
        {
            if (ApiClient.Instance == null) return false;
            var res = await ApiClient.Instance.PostAsync<object, FriendResponse>(ApiEndpoints.FriendAccept(friendId), null);
            if (res.IsSuccess) { await RefreshAllSocialAsync(); return true; }
            return false;
        }

        public async Task<bool> ClaimGiftAsync(string giftId)
        {
            if (ApiClient.Instance == null) return false;
            var res = await ApiClient.Instance.PostAsync<object, GiftResponse>(ApiEndpoints.GiftClaim(giftId), null);
            if (res.IsSuccess)
            {
                GameEvents.TriggerNotification("Quà tặng", $"Đã nhận quà từ bạn bè!");
                await RefreshAllSocialAsync();
                return true;
            }
            return false;
        }

        public async Task<bool> CreateGuildAsync(string name, string desc)
        {
            if (ApiClient.Instance == null) return false;
            var res = await ApiClient.Instance.PostAsync<GuildCreateRequest, GuildResponse>(
                ApiEndpoints.Guilds, new GuildCreateRequest { Name = name, Description = desc });
            if (res.IsSuccess)
            {
                GameEvents.TriggerNotification("Bang hội", $"Đã thành lập bang hội {name}!");
                await RefreshAllSocialAsync();
                return true;
            }
            GameEvents.TriggerNotification("Lỗi bang hội", res.FriendlyErrorMessage);
            return false;
        }

        public async Task<bool> SendChatMessageAsync(string channel, string content)
        {
            if (ApiClient.Instance == null) return false;
            var res = await ApiClient.Instance.PostAsync<SendChatMessageRequest, ChatMessageResponse>(
                ApiEndpoints.ChatsSend, new SendChatMessageRequest { Channel = channel, Content = content });
            if (res.IsSuccess && res.Data != null)
            {
                ChatMessages.Add(res.Data);
                GameEvents.TriggerSocialUpdated();
                return true;
            }
            return false;
        }
    }
}
