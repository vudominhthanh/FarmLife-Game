using System.Collections.Generic;
using System.Threading.Tasks;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.AIChat
{
    public class AIChatService : MonoBehaviour
    {
        private class LocalChunk
        {
            public string[] Keywords;
            public string Answer;
        }

        private readonly List<LocalChunk> localFallbackBase = new()
        {
            new LocalChunk { Keywords = new[] { "mùa vụ", "nhà kính", "trồng cây" }, Answer = "Cẩm nang cục bộ: cây trồng và hoa trong catalog hiện tại trồng được quanh năm; nhà kính giúp trồng trong nhà, tránh thời tiết khắc nghiệt ngoài trời." },
            new LocalChunk { Keywords = new[] { "cối xay", "bột mì", "bột ngô", "thức ăn gia súc" }, Answer = "Cẩm nang cục bộ: cối xay gió chế biến nông sản thành bột mì, bột ngô, thức ăn gia súc và bánh mì bí ngô theo công thức trong game." },
            new LocalChunk { Keywords = new[] { "silo", "storage", "nhà kho", "rương gỗ" }, Answer = "Cẩm nang cục bộ: Silo chuyên bảo quản nông sản thu hoạch chống hỏng; Storage chứa công cụ, hạt giống, cá, sản phẩm vật nuôi và nguyên liệu; Rương gỗ chứa vật phẩm thông thường." },
            new LocalChunk { Keywords = new[] { "năng lượng", "thể lực", "ngủ hồi", "kiệt sức" }, Answer = "Cẩm nang cục bộ: ngủ tại giường nhà chính hoặc ăn thực phẩm để hồi năng lượng; đừng để năng lượng cạn về 0 khi đang làm nông." }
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

            string lower = (question ?? string.Empty).ToLowerInvariant();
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
                Answer = "Mình chưa thấy thông tin đó trong cẩm nang FarmLife. Bạn thử hỏi về trồng trọt, nhà kính, chăn nuôi, cối xay gió, Silo/Storage, năng lượng, thương nhân Lily hoặc giá thị trường nhé.",
                CitedChunkTitles = new List<string>()
            };
        }
    }
}
