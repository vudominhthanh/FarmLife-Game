using FarmLife.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.NPC
{
    /// <summary>
    /// Simple NPC Greeting Dialogue Bar attached to NPC_Chat in Home.unity.
    /// Shows short greeting from the visiting Merchant/Villager; clicking anywhere opens NPCMerchant or NPCVillager.
    /// </summary>
    public class NPCDialogueUI : MonoBehaviour
    {
        [Header("Window Root & Greeting Text")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private TMP_Text npcNameText;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private Button clickAnywhereButton;
        [SerializeField] private Button closeButton;

        private NPCDialogueController controller;
        private NpcRoleType activeRole = NpcRoleType.Merchant;
        private int openedFrame = -1;

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        public void Bind(NPCDialogueController ctrl)
        {
            controller = ctrl;

            if (clickAnywhereButton != null)
            {
                clickAnywhereButton.onClick.RemoveAllListeners();
                clickAnywhereButton.onClick.AddListener(AdvanceToTradeWindow);
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            Close();
        }

        private void OnEnable() => GameEvents.OnWindowToggled += HandleWindowToggled;
        private void OnDisable() => GameEvents.OnWindowToggled -= HandleWindowToggled;

        private void HandleWindowToggled(string id, bool open)
        {
            if (id == "npc_chat_window")
            {
                if (open) ShowEncounter("npc_merchant_lily", NpcRoleType.Merchant);
                else Close();
            }
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount <= openedFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                AdvanceToTradeWindow();
            }
        }

        public void ShowEncounter(string npcCode, NpcRoleType role, string customDisplayName = null, string customGreeting = null)
        {
            activeRole = role;
            openedFrame = Time.frameCount;

            if (windowRoot != null) windowRoot.SetActive(true);
            PauseManager.Instance?.SetPause("npc_chat_window", true);

            if (npcNameText != null)
            {
                npcNameText.text = !string.IsNullOrEmpty(customDisplayName)
                    ? customDisplayName
                    : (role == NpcRoleType.Merchant ? "Thuong Nhan Lily" : "Truong Lang Elder");
            }

            if (dialogueText != null)
            {
                string msg = !string.IsNullOrEmpty(customGreeting)
                    ? customGreeting
                    : (role == NpcRoleType.Merchant
                        ? "Xin chao nong dan! Toi mang den nhieu hat giong & thu mua nong san gia tot day!"
                        : "Chao chau! Dan lang dang dat mua nong san tuoi, hay xem hoa don cua chung toi nhe!");
                dialogueText.text = $"{msg}\n<size=80%><i>(An chuot vao bat ky dau de mo bang giao dich...)</i></size>";
            }
        }

        private void AdvanceToTradeWindow()
        {
            Close();
            if (activeRole == NpcRoleType.Merchant)
                GameEvents.TriggerWindowToggled("merchant_window", true);
            else
                GameEvents.TriggerWindowToggled("villager_window", true);
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("npc_chat_window", false);
        }
    }
}
