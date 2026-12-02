using System.Collections.Generic;
using FarmLife.Core;
using FarmLife.Inventory;
using FarmLife.TimeSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace FarmLife.Containers
{
    /// <summary>
    /// Shared Container UI for Chest (2 panels + seasonal left image), Silo (spoilage protection), and Storage (category tabs).
    /// Preserves ChestUI.cs.meta GUID compatibility.
    /// </summary>
    public class ContainerUI : MonoBehaviour
    {
        [Header("Shared / Chest Window Root")]
        [FormerlySerializedAs("root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleRuleText;

        [Header("Optional Dedicated Silo & Storage Roots")]
        [SerializeField] private GameObject siloWindowRoot;
        [SerializeField] private Transform siloSlotsParent;
        [SerializeField] private Button siloCloseButton;
        [SerializeField] private GameObject storageWindowRoot;
        [SerializeField] private Transform storageSlotsParent;
        [SerializeField] private Button storageCloseButton;

        [Header("Left Panel: Seasonal Visual + Item Info")]
        [SerializeField] private Image seasonIllustrationImage;
        [SerializeField] private Sprite springSprite;
        [SerializeField] private Sprite summerSprite;
        [SerializeField] private Sprite autumnSprite;
        [SerializeField] private Sprite winterSprite;
        [SerializeField] private ItemInfoPanelUI infoPanel;

        [Header("Right Panel: Slots Grid")]
        [FormerlySerializedAs("slotsParent")]
        [SerializeField] private Transform slotsParent;
        [FormerlySerializedAs("slotPrefab")]
        [SerializeField] private GameObject slotPrefab;
        [SerializeField] private List<InventorySlotUI> spawnedSlots = new();

        [Header("Storage Filter Tabs (Visible in Storage mode)")]
        [SerializeField] private GameObject filterTabsBar;
        [SerializeField] private Button tabAllButton;
        [SerializeField] private Button tabFishButton;
        [SerializeField] private Button tabAnimalButton;
        [SerializeField] private Button tabToolButton;
        [SerializeField] private Button tabSeedButton;

        [Header("Actions")]
        [SerializeField] private Button takeAllButton;
        [SerializeField] private Button closeButton;

        private readonly List<InventorySlotUI> siloSpawnedSlots = new();
        private readonly List<InventorySlotUI> storageSpawnedSlots = new();

        private ContainerController controller;

        public bool IsOpen =>
            (windowRoot != null && windowRoot.activeSelf) ||
            (siloWindowRoot != null && siloWindowRoot.activeSelf) ||
            (storageWindowRoot != null && storageWindowRoot.activeSelf);

        private void Awake()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            if (siloWindowRoot != null) siloWindowRoot.SetActive(false);
            if (storageWindowRoot != null) storageWindowRoot.SetActive(false);
        }

        public void Bind(ContainerController ctrl)
        {
            controller = ctrl;

            if (takeAllButton != null)
            {
                takeAllButton.onClick.RemoveAllListeners();
                takeAllButton.onClick.AddListener(() => { controller?.TakeAllToBackpack(); RefreshAll(); });
            }
            BindCloseBtn(closeButton);
            BindCloseBtn(siloCloseButton);
            BindCloseBtn(storageCloseButton);

            BindFilterButton(tabAllButton, null);
            BindFilterButton(tabFishButton, ItemType.Fish);
            BindFilterButton(tabAnimalButton, ItemType.AnimalProduct);
            BindFilterButton(tabToolButton, ItemType.Tool);
            BindFilterButton(tabSeedButton, ItemType.Seed);
        }

        private void BindCloseBtn(Button btn)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => controller?.CloseContainer());
        }

        private void BindFilterButton(Button btn, ItemType? filter)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                controller?.SetStorageFilter(filter);
                RefreshAll();
            });
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += HandleWindowToggled;
            GameEvents.OnContainerChanged += HandleContainerChanged;
            GameEvents.OnSeasonChanged += HandleSeasonChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= HandleWindowToggled;
            GameEvents.OnContainerChanged -= HandleContainerChanged;
            GameEvents.OnSeasonChanged -= HandleSeasonChanged;
        }

        private void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                controller?.CloseContainer();
            }
        }

        private void HandleWindowToggled(string windowId, bool open)
        {
            if (windowId == "container_window")
            {
                if (open) Open();
                else Close();
            }
        }

        private void HandleContainerChanged(string id)
        {
            if (IsOpen && controller?.ActiveContainerData != null && id == controller.ActiveContainerData.ContainerId)
            {
                RefreshAll();
            }
        }

        private void HandleSeasonChanged(Season s)
        {
            if (IsOpen) UpdateSeasonIllustration(s);
        }

        public void Open()
        {
            var type = controller?.ActiveContainerData != null ? controller.ActiveContainerData.ContainerType : ContainerType.Chest;
            if (windowRoot != null) windowRoot.SetActive(false);
            if (siloWindowRoot != null) siloWindowRoot.SetActive(false);
            if (storageWindowRoot != null) storageWindowRoot.SetActive(false);

            GameObject activeWin = GetTargetWindow(type);
            if (activeWin != null) activeWin.SetActive(true);

            PauseManager.Instance?.SetPause("container_window", true);
            infoPanel?.Clear();
            Season currentSeason = TimeController.Instance != null ? TimeController.Instance.CurrentSeason : Season.Spring;
            UpdateSeasonIllustration(currentSeason);
            RefreshAll();
        }

        public void Close()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
            if (siloWindowRoot != null) siloWindowRoot.SetActive(false);
            if (storageWindowRoot != null) storageWindowRoot.SetActive(false);
            PauseManager.Instance?.SetPause("container_window", false);
        }

        private GameObject GetTargetWindow(ContainerType type)
        {
            if (type == ContainerType.Silo && siloWindowRoot != null) return siloWindowRoot;
            if (type == ContainerType.Storage && storageWindowRoot != null) return storageWindowRoot;
            return windowRoot;
        }

        private void UpdateSeasonIllustration(Season season)
        {
            if (seasonIllustrationImage == null) return;
            Sprite s = season switch
            {
                Season.Summer => summerSprite,
                Season.Autumn => autumnSprite,
                Season.Winter => winterSprite,
                _ => springSprite
            };
            if (s != null) seasonIllustrationImage.sprite = s;
        }

        public void RefreshAll()
        {
            if (controller == null) return;
            var data = controller.ActiveContainerData;
            var container = controller.GetActiveContainer();
            if (data == null || container == null) return;

            if (titleText != null) titleText.text = data.Title;

            if (subtitleRuleText != null)
            {
                subtitleRuleText.text = data.ContainerType switch
                {
                    ContainerType.Silo => "Chỉ chứa nông sản thu hoạch. Bảo quản trong Silo giúp không bị hỏng theo thời gian!",
                    ContainerType.Storage => "Chứa cá, sản phẩm vật nuôi, dụng cụ và hạt giống.",
                    _ => "Rương chứa đồ cá nhân (Nông sản để lâu ngoài Silo sẽ giảm độ tươi)."
                };
            }

            if (filterTabsBar != null) filterTabsBar.SetActive(data.ContainerType == ContainerType.Storage);

            Transform targetParent = slotsParent;
            List<InventorySlotUI> targetPool = spawnedSlots;
            if (data.ContainerType == ContainerType.Silo && siloWindowRoot != null && siloSlotsParent != null)
            {
                targetParent = siloSlotsParent;
                targetPool = siloSpawnedSlots;
            }
            else if (data.ContainerType == ContainerType.Storage && storageWindowRoot != null && storageSlotsParent != null)
            {
                targetParent = storageSlotsParent;
                targetPool = storageSpawnedSlots;
            }

            if (targetParent == null) return;

            while (targetPool.Count < container.Capacity)
            {
                GameObject obj = slotPrefab != null
                    ? Instantiate(slotPrefab, targetParent)
                    : CreateFallbackContainerSlot(targetParent, targetPool.Count);

                var slotUI = obj.GetComponent<InventorySlotUI>();
                if (slotUI == null) slotUI = obj.AddComponent<InventorySlotUI>();
                slotUI.OnSlotClicked += (cid, idx) =>
                {
                    var clickedStack = container.GetSlot(idx);
                    infoPanel?.ShowStack(clickedStack);
                };
                slotUI.OnItemDroppedOnSlot += (fc, fs, tc, ts) => controller.MoveSlot(fc, fs, tc, ts);
                targetPool.Add(slotUI);
            }

            ItemType? filter = data.ContainerType == ContainerType.Storage ? controller.ActiveStorageFilter : null;
            bool showSpoilage = !container.IsSpoilageProtected;

            for (int i = 0; i < targetPool.Count; i++)
            {
                if (i >= container.Capacity)
                {
                    targetPool[i].gameObject.SetActive(false);
                    continue;
                }

                var stack = container.GetSlot(i);
                bool matchesFilter = !filter.HasValue || stack == null || stack.IsEmpty ||
                                     (stack.Definition != null && stack.Definition.Category == filter.Value);

                targetPool[i].gameObject.SetActive(matchesFilter);
                if (matchesFilter)
                {
                    targetPool[i].Bind(i, container.ContainerId, stack, false, showSpoilage);
                }
            }
        }

        private static GameObject CreateFallbackContainerSlot(Transform parent, int index)
        {
            var rootGo = new GameObject($"ContainerSlot_{index}", typeof(RectTransform), typeof(Image), typeof(InventorySlotUI));
            rootGo.transform.SetParent(parent, false);
            var bg = rootGo.GetComponent<Image>();
            bg.color = new Color(0.28f, 0.22f, 0.16f, 0.96f);

            var hlGo = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
            hlGo.transform.SetParent(rootGo.transform, false);
            var hrt = hlGo.GetComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.sizeDelta = Vector2.zero;
            var hlImg = hlGo.GetComponent<Image>();
            hlImg.color = new Color(1f, 0.85f, 0.25f, 0.45f);
            hlImg.raycastTarget = false;
            hlImg.enabled = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rootGo.transform, false);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.14f, 0.14f); irt.anchorMax = new Vector2(0.86f, 0.86f);
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.enabled = false;

            var txtGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rootGo.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(4f, 2f); trt.offsetMax = new Vector2(-4f, -2f);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 15f;
            tmp.alignment = TextAlignmentOptions.BottomRight;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return rootGo;
        }
    }
}
