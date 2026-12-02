using System.Threading.Tasks;
using FarmLife.Core.Network;
using UnityEngine;

namespace FarmLife.AIChat
{
    public class AIChatController : MonoBehaviour
    {
        private AIChatService service;

        private void Awake()
        {
            service = GetComponent<AIChatService>() ?? gameObject.AddComponent<AIChatService>();
        }

        public Task<AskGuideResponse> AskAsync(string question, string category = null)
        {
            return service.AskGuideAsync(question, category);
        }
    }
}
