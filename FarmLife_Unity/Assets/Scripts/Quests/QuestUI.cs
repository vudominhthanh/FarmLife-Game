using FarmLife.Core;
using FarmLife.HUD;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.Quests
{
    /// <summary>
    /// Displays daily + AI quests on QuestBar in Home.unity with Left SideDrawer collapsible edge tab.
    /// </summary>
    public class QuestUI : MonoBehaviour
    {
        [Header("QuestBar References")]
        [SerializeField] private GameObject questBarRoot;
        [SerializeField] private SideDrawerPanel sideDrawer;
        [SerializeField] private TMP_Text summaryQuestText;
        [SerializeField] private Transform questListParent;
        [SerializeField] private GameObject questCardPrefab;
        [SerializeField] private Button toggleExpandButton;
        [SerializeField] private Button claimFirstCompletedButton;

        private QuestController controller;
        private bool isExpanded = true;

        public void Bind(QuestController ctrl)
        {
            controller = ctrl;
            if (sideDrawer == null) sideDrawer = GetComponent<SideDrawerPanel>();
            if (sideDrawer != null)
            {
                if (questBarRoot != null && !questBarRoot.activeSelf) questBarRoot.SetActive(true);
                sideDrawer.InitializeIfNeeded();
            }

            if (toggleExpandButton != null)
            {
                toggleExpandButton.onClick.RemoveAllListeners();
                toggleExpandButton.onClick.AddListener(() =>
                {
                    if (sideDrawer != null)
                    {
                        sideDrawer.Toggle();
                    }
                    else
                    {
                        isExpanded = !isExpanded;
                        if (questListParent != null) questListParent.gameObject.SetActive(isExpanded);
                    }
                });
            }
            if (claimFirstCompletedButton != null)
            {
                claimFirstCompletedButton.onClick.RemoveAllListeners();
                claimFirstCompletedButton.onClick.AddListener(ClaimFirstCompleted);
            }
            RefreshUI();
        }

        private void Update()
        {
            if (sideDrawer != null && Input.GetKeyDown(KeyCode.J) && (PauseManager.Instance == null || !PauseManager.Instance.IsPaused))
            {
                sideDrawer.Toggle();
            }
        }

        private void OnEnable() => GameEvents.OnQuestsRefreshed += RefreshUI;
        private void OnDisable() => GameEvents.OnQuestsRefreshed -= RefreshUI;

        private void ClaimFirstCompleted()
        {
            if (controller == null || controller.Service == null) return;
            foreach (var q in controller.Service.ActiveQuests)
            {
                if (q.IsCompleted && !q.IsClaimed)
                {
                    controller.ClaimQuest(q);
                    return;
                }
            }
        }

        public void RefreshUI()
        {
            if (controller == null || controller.Service == null) return;
            var quests = controller.Service.ActiveQuests;
            int activeCount = quests.FindAll(q => !q.IsClaimed).Count;
            if (sideDrawer != null) sideDrawer.SetBadgeCount(activeCount);

            if (summaryQuestText != null)
            {
                QuestViewItem primary = quests.Find(q => !q.IsClaimed);
                if (primary != null)
                {
                    string prefix = primary.IsAiGenerated ? "[AI]" : "[NV]";
                    string status = primary.IsCompleted ? "(Nhan thuong!)" : $"[{primary.CurrentProgress}/{primary.TargetAmount}]";
                    summaryQuestText.text = $"{prefix} {primary.Title} {status}";
                }
                else
                {
                    summaryQuestText.text = "Khong co nhiem vu moi";
                }
            }

            if (questListParent == null) return;
            foreach (Transform child in questListParent) Destroy(child.gameObject);

            foreach (var q in quests)
            {
                if (q.IsClaimed) continue;
                GameObject row = questCardPrefab != null
                    ? Instantiate(questCardPrefab, questListParent)
                    : new GameObject($"Quest_{q.QuestCode}");
                if (questCardPrefab == null) row.transform.SetParent(questListParent, false);

                var txt = row.GetComponentInChildren<TMP_Text>() ?? row.AddComponent<TextMeshProUGUI>();
                string tag = q.IsAiGenerated ? "[AI NPC]" : "[Nhiệm vụ]";
                txt.text = $"{tag} {q.Title} ({q.CurrentProgress}/{q.TargetAmount})";
                txt.fontSize = 15;

                var btn = row.GetComponentInChildren<Button>();
                if (btn != null)
                {
                    btn.interactable = q.IsCompleted && !q.IsClaimed;
                    var captured = q;
                    btn.onClick.AddListener(() => controller.ClaimQuest(captured));
                }
            }
        }
    }
}
