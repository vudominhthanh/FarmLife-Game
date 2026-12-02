using FarmLife.Core;
using UnityEngine;

namespace FarmLife.NPC
{
    /// <summary>
    /// Attached to the single alternating World NPC visitor character.
    /// Pressing [E] nearby or clicking the character opens NPC_Chat greeting -> click anywhere to open Merchant/Villager UI.
    /// </summary>
    public class NpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string npcCode = "npc_merchant_lily";
        [SerializeField] private string displayName = "Thuong Nhan Lily";
        [SerializeField] private string greetingMessage = "Xin chao! Toi co nhieu hat giong va hang hoa hom nay.";
        [SerializeField] private NpcRoleType npcRole = NpcRoleType.Merchant;

        public NpcRoleType NpcRole => npcRole;
        public string NpcCode => npcCode;

        public string InteractionPrompt => npcRole == NpcRoleType.Merchant
            ? "Nhan [E] / Click de noi chuyen voi Thuong Nhan"
            : "Nhan [E] / Click de xem Hoa Don Dan Lang";

        public void Configure(string code, NpcRoleType role, string nameOverride = null, string greetingOverride = null)
        {
            npcCode = code;
            npcRole = role;
            if (!string.IsNullOrEmpty(nameOverride)) displayName = nameOverride;
            if (!string.IsNullOrEmpty(greetingOverride)) greetingMessage = greetingOverride;
        }

        public void Interact(GameObject player)
        {
            var ui = Object.FindAnyObjectByType<NPCDialogueUI>(FindObjectsInactive.Include);
            if (ui != null)
            {
                ui.ShowEncounter(npcCode, npcRole, displayName, greetingMessage);
            }
            else
            {
                GameEvents.TriggerWindowToggled(npcRole == NpcRoleType.Merchant ? "merchant_window" : "villager_window", true);
            }
        }
    }
}
