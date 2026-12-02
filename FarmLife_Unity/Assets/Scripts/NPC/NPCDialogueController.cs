using System.Threading.Tasks;
using FarmLife.Core;
using FarmLife.Core.Network;
using FarmLife.Quests;
using UnityEngine;

namespace FarmLife.NPC
{
    public enum NpcRoleType { Villager = 0, Merchant = 1 }

    /// <summary>
    /// Routes NPC interactions to AI dialogue bar, MerchantUI, VillagerOrderUI, or AI Quest Generation.
    /// </summary>
    public class NPCDialogueController : MonoBehaviour
    {
        private NPCService npcService;
        private QuestService questService;

        public string CurrentNpcCode { get; private set; }
        public NpcRoleType CurrentNpcRole { get; private set; }

        private void Awake()
        {
            npcService = GetComponent<NPCService>() ?? gameObject.AddComponent<NPCService>();
        }

        public void Bind(QuestService qService) => questService = qService;

        public async Task<NpcTalkResponse> StartEncounterAsync(string npcCode, NpcRoleType role, string greeting = "Xin chào!")
        {
            CurrentNpcCode = npcCode;
            CurrentNpcRole = role;
            return await npcService.TalkToNpcAsync(npcCode, greeting);
        }

        public Task<NpcTalkResponse> SendReplyAsync(string message)
        {
            return npcService.TalkToNpcAsync(string.IsNullOrEmpty(CurrentNpcCode) ? "npc_mayor_elder" : CurrentNpcCode, message);
        }

        public void OpenTradeWindowForCurrentNpc()
        {
            if (CurrentNpcRole == NpcRoleType.Merchant) GameEvents.TriggerWindowToggled("merchant_window", true);
            else GameEvents.TriggerWindowToggled("villager_window", true);
        }

        public async Task<bool> RequestAiQuestAsync()
        {
            if (questService == null || string.IsNullOrEmpty(CurrentNpcCode)) return false;
            var res = await questService.GenerateAiQuestFromNpcAsync(CurrentNpcCode);
            if (res != null)
            {
                GameEvents.TriggerNotification("Nhiệm vụ mới từ NPC!", res.DialogueText ?? "Hãy kiểm tra QuestBar!");
                return true;
            }
            return false;
        }
    }
}
