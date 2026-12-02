using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.AIChat
{
    /// <summary>
    /// Calls Backend RAG Knowledge Guide (/api/v1/ai/guide/ask) with local fallback when offline.
    /// </summary>
    public class AIChatService : MonoBehaviour
    {
        private class LocalChunk
        {
            public string[] Keywords;
            public string Answer;
        }

        private readonly List<LocalChunk> localFallbackBase = new()
        {
            new LocalChunk { Keywords = new[] { "mùa", "xuân", "hạ", "thu", "đông", "trồng" }, Answer = "🌱 **Cẩm Nang Mùa Vụ:** Mùa Xuân trồng Lúa Mì & Cà Rốt; Mùa Hạ trồng Cà Chua; Mùa Thu trồng Bí Ngô; Mùa Đông trồng trong Nhà Kính!" },
            new LocalChunk { Keywords = new[] { "cối xay", "chế biến", "bột" }, Answer = "💨 **Cối Xay Gió:** Bỏ nông sản vào ô Input bên phải phía trên, chọn công thức bên trái, thành phẩm sẽ ra ở ô phía dưới!" },
            new LocalChunk { Keywords = new[] { "silo", "storage", "kho", "hỏng" }, Answer = "🏗️ **Kho Bãi:** Silo bảo quản nông sản thu hoạch chống hỏng theo thời gian. Storage chứa cá, sản phẩm vật nuôi, dụng cụ và hạt giống." },
            new LocalChunk { Keywords = new[] { "năng lượng", "ngủ", "cấp cứu" }, Answer = "⚡ **Năng Lượng:** Ngủ tại giường nhà chính để hồi 100% năng lượng. Nếu kiệt sức (0), bạn sẽ bị phạt 100 Coins phí cấp cứu!" }
        };

        public async Task<AskGuideResponse> AskGuideAsync(string question, string category = null)
        {
            if (AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode && ApiClient.Instance != null)
            {
                var req = new AskGuideRequest { Question = question, Category = category };
                var res = await ApiClient.Instance.PostAsync<AskGuideRequest, AskGuideResponse>(ApiEndpoints.AiGuideAsk, req);
                if (res.IsSuccess && res.Data != null && !string.IsNullOrEmpty(res.Data.Answer))
                {
                    return res.Data;
                }
            }

            // Local fallback
            string lower = question.ToLowerInvariant();
            foreach (var c in localFallbackBase)
            {
                foreach (var kw in c.Keywords)
                {
                    if (lower.Contains(kw))
                    {
                        return new AskGuideResponse { Question = question, Answer = c.Answer, CitedChunkTitles = new List<string> { "Cẩm nang cục bộ" } };
                    }
                }
            }

            return new AskGuideResponse
            {
                Question = question,
                Answer = "📖 Tôi chưa tìm thấy mục chính xác. Bạn có thể hỏi về: mùa vụ, nhà kính, cối xay gió, Silo/Storage hoặc năng lượng!",
                CitedChunkTitles = new List<string>()
            };
        }
    }
}
