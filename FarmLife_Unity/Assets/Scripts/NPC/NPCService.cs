using System.Threading.Tasks;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.NPC
{
    /// <summary>
    /// Calls Backend AI NPC Service (/api/v1/ai/npc/{npcCode}/talk).
    /// </summary>
    public class NPCService : MonoBehaviour
    {
        public async Task<NpcTalkResponse> TalkToNpcAsync(string npcCode, string message)
        {
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null)
            {
                var req = new NpcTalkRequest { Message = message };
                var res = await ApiClient.Instance.PostAsync<NpcTalkRequest, NpcTalkResponse>(
                    ApiEndpoints.AiNpcTalk(npcCode), req);
                if (res.IsSuccess && res.Data != null) return res.Data;
            }

            return new NpcTalkResponse
            {
                NpcCode = npcCode,
                NpcName = npcCode.Contains("merchant") ? "Thương Nhân Lily"
                        : (npcCode.Contains("blacksmith") ? "Thợ Rèn Gorn" : "Trưởng Làng Elder"),
                Reply = npcCode.Contains("merchant")
                    ? "Tôi có hạt giống mới và nông sản giá AI rất tốt đây! Bạn muốn xem hàng không?"
                    : "Chào bạn! Nông trại của tôi đang cần thu mua thêm một ít nông sản tươi.",
                FsmState = "FRIENDLY"
            };
        }
    }
}
