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
        private ScrollRect questScrollRect;
        private bool layoutConfigured;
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

            EnsureQuestListLayout();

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
            EnsureQuestListLayout();

            var quests = controller.Service.ActiveQuests;
            int activeCount = quests.FindAll(q => !q.IsClaimed).Count;
            bool hasClaimable = quests.Exists(q => q.IsCompleted && !q.IsClaimed);
            if (sideDrawer != null) sideDrawer.SetBadgeCount(activeCount);

            if (claimFirstCompletedButton != null)
            {
                claimFirstCompletedButton.interactable = hasClaimable;
                var btnTxt = claimFirstCompletedButton.GetComponentInChildren<TMP_Text>(true);
                if (btnTxt != null && btnTxt.fontSize < 20f) btnTxt.fontSize = 20f;
            }

            if (summaryQuestText != null)
            {
                QuestViewItem primary = quests.Find(q => !q.IsClaimed);
                if (primary != null)
                {
                    string prefix = primary.IsAiGenerated ? "[AI]" : "[NV]";
                    string status = primary.IsCompleted ? "(Nhận thưởng!)" : $"[{primary.CurrentProgress}/{primary.TargetAmount}]";
                    summaryQuestText.text = $"{prefix} {primary.Title} {status}";
                }
                else
                {
                    summaryQuestText.text = "Nhiệm Vụ Nông Trại";
                }
            }

            if (questListParent == null) return;
            foreach (Transform child in questListParent) Destroy(child.gameObject);

            if (activeCount == 0)
            {
                CreateEmptyQuestNotice();
            }
            else
            {
                foreach (var q in quests)
                {
                    if (q.IsClaimed) continue;
                    CreateQuestCard(q);
                }
            }

            if (questListParent is RectTransform listRt)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
            }
        }

        private void EnsureQuestListLayout()
        {
            if (summaryQuestText != null)
            {
                summaryQuestText.enableAutoSizing = true;
                summaryQuestText.fontSizeMin = 17f;
                summaryQuestText.fontSizeMax = 24f;
                summaryQuestText.textWrappingMode = TextWrappingModes.Normal;
                summaryQuestText.alignment = TextAlignmentOptions.Center;
                summaryQuestText.margin = new Vector4(12f, 2f, 12f, 2f);
            }

            if (layoutConfigured || questListParent == null) return;
            layoutConfigured = true;

            if (questListParent is RectTransform listRt)
            {
                if (questListParent.GetComponentInParent<ScrollRect>() == null && listRt.parent != null)
                {
                    var vpGo = new GameObject("QuestScrollViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
                    vpGo.transform.SetParent(listRt.parent, false);
                    var vpRt = vpGo.GetComponent<RectTransform>();
                    vpRt.anchorMin = listRt.anchorMin;
                    vpRt.anchorMax = listRt.anchorMax;
                    vpRt.pivot = listRt.pivot;
                    vpRt.anchoredPosition = listRt.anchoredPosition;
                    vpRt.sizeDelta = listRt.sizeDelta;
                    vpGo.transform.SetSiblingIndex(listRt.GetSiblingIndex());

                    var vpImg = vpGo.GetComponent<Image>();
                    vpImg.color = new Color(0f, 0f, 0f, 0.01f);

                    listRt.SetParent(vpRt, false);
                    listRt.anchorMin = new Vector2(0f, 1f);
                    listRt.anchorMax = new Vector2(1f, 1f);
                    listRt.pivot = new Vector2(0.5f, 1f);
                    listRt.anchoredPosition = Vector2.zero;
                    listRt.sizeDelta = Vector2.zero;

                    questScrollRect = vpGo.GetComponent<ScrollRect>();
                    questScrollRect.viewport = vpRt;
                    questScrollRect.content = listRt;
                    questScrollRect.horizontal = false;
                    questScrollRect.vertical = true;
                    questScrollRect.scrollSensitivity = 28f;
                }

                var csf = questListParent.GetComponent<ContentSizeFitter>() ?? questListParent.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            var vlg = questListParent.GetComponent<VerticalLayoutGroup>() ?? questListParent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 8);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        private TMP_FontAsset ResolveUiFont()
        {
            if (summaryQuestText != null && summaryQuestText.font != null) return summaryQuestText.font;
            return claimFirstCompletedButton != null ? claimFirstCompletedButton.GetComponentInChildren<TMP_Text>(true)?.font : null;
        }

        private void CreateEmptyQuestNotice()
        {
            var card = new GameObject("EmptyQuestNotice", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(questListParent, false);
            card.GetComponent<Image>().color = new Color(0.18f, 0.12f, 0.08f, 0.65f);

            var vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(card.transform, false);
            var txt = txtGo.GetComponent<TextMeshProUGUI>();
            txt.text = "Hiện chưa có nhiệm vụ mới.\nHãy trồng cây hoặc trò chuyện cùng NPC!";
            txt.fontSize = 20f;
            txt.color = new Color(0.98f, 0.94f, 0.85f, 0.95f);
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.alignment = TextAlignmentOptions.Center;
            var font = ResolveUiFont();
            if (font != null) txt.font = font;
        }

        private void CreateQuestCard(QuestViewItem q)
        {
            string tag = q.IsAiGenerated ? "[AI NPC]" : "[Nhiệm vụ]";
            string formatted = $"<b>{tag}</b> {q.Title}\n<size=90%><color=#FFE082>Tiến độ: {q.CurrentProgress}/{q.TargetAmount}</color> • <color=#A5D6A7>+{q.RewardCoins} Xu</color></size>";
            var font = ResolveUiFont();

            if (questCardPrefab != null)
            {
                GameObject row = Instantiate(questCardPrefab, questListParent);
                row.name = $"Quest_{q.QuestCode}";
                var txt = row.GetComponentInChildren<TMP_Text>() ?? row.AddComponent<TextMeshProUGUI>();
                txt.text = formatted;
                txt.fontSize = 21f;
                txt.textWrappingMode = TextWrappingModes.Normal;
                if (font != null) txt.font = font;

                var btn = row.GetComponentInChildren<Button>();
                if (btn != null)
                {
                    btn.interactable = q.IsCompleted && !q.IsClaimed;
                    var captured = q;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => controller.ClaimQuest(captured));
                }
                return;
            }

            var cardGo = new GameObject($"Quest_{q.QuestCode}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            cardGo.transform.SetParent(questListParent, false);
            cardGo.GetComponent<Image>().color = q.IsCompleted
                ? new Color(0.18f, 0.30f, 0.16f, 0.90f)
                : new Color(0.18f, 0.12f, 0.08f, 0.84f);

            var hlg = cardGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 10, 10);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var txtObj = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            txtObj.transform.SetParent(cardGo.transform, false);
            var infoTxt = txtObj.GetComponent<TextMeshProUGUI>();
            infoTxt.text = formatted;
            infoTxt.fontSize = 21f;
            infoTxt.color = new Color(0.99f, 0.96f, 0.88f, 1f);
            infoTxt.textWrappingMode = TextWrappingModes.Normal;
            infoTxt.alignment = TextAlignmentOptions.MidlineLeft;
            if (font != null) infoTxt.font = font;

            var txtLe = txtObj.GetComponent<LayoutElement>();
            txtLe.flexibleWidth = 1f;
            txtLe.minHeight = 42f;

            var btnGo = new GameObject("ClaimBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(cardGo.transform, false);
            btnGo.GetComponent<Image>().color = q.IsCompleted
                ? new Color(0.24f, 0.65f, 0.30f, 1f)
                : new Color(0.36f, 0.28f, 0.20f, 0.85f);
            var btnLe = btnGo.GetComponent<LayoutElement>();
            btnLe.minWidth = 78f;
            btnLe.preferredHeight = 38f;

            var btnTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            var bRt = btnTxtGo.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            var bTxt = btnTxtGo.GetComponent<TextMeshProUGUI>();
            bTxt.text = q.IsCompleted ? "Nhận" : "Làm";
            bTxt.fontSize = 19f;
            bTxt.color = Color.white;
            bTxt.alignment = TextAlignmentOptions.Center;
            if (font != null) bTxt.font = font;

            var claimBtn = btnGo.GetComponent<Button>();
            claimBtn.interactable = q.IsCompleted && !q.IsClaimed;
            var cap = q;
            claimBtn.onClick.AddListener(() => controller.ClaimQuest(cap));
        }
    }
}
