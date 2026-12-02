using FarmLife.Containers;
using FarmLife.Core;
using FarmLife.Farming;
using FarmLife.Inventory;
using FarmLife.Production;
using FarmLife.TimeSystem;
using FarmLife.Trading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLife.HUD
{
    /// <summary>
    /// Collapsible HUD Quick-Bar allowing 1-click Open / Hide of every individual building
    /// & farm feature panel (Backpack, Chest, Windmill, Silo, Storage, Greenhouse, House, Merchant, Villager).
    /// </summary>
    public class BuildingQuickBarUI : MonoBehaviour
    {
        [Header("Dock Header & Collapsible Body")]
        [SerializeField] private Button toggleBarButton;
        [SerializeField] private TMP_Text toggleBarLabel;
        [SerializeField] private GameObject buttonsContainer;
        [SerializeField] private bool startExpanded = true;

        [Header("Individual Feature / Building Buttons")]
        [SerializeField] private Button inventoryButton;
        [SerializeField] private Button chestButton;
        [SerializeField] private Button windmillButton;
        [SerializeField] private Button siloButton;
        [SerializeField] private Button storageButton;
        [SerializeField] private Button greenhouseButton;
        [SerializeField] private Button houseSleepButton;
        [SerializeField] private Button merchantButton;
        [SerializeField] private Button villagerButton;

        private bool isExpanded = true;

        private void Awake()
        {
            isExpanded = startExpanded;
            ApplyExpandedState();
        }

        private void Start()
        {
            BindAllButtons();
        }

        public void BindAllButtons()
        {
            if (toggleBarButton != null)
            {
                toggleBarButton.onClick.RemoveAllListeners();
                toggleBarButton.onClick.AddListener(ToggleBar);
            }

            if (inventoryButton != null) inventoryButton.gameObject.SetActive(false);

            BindToggle(chestButton, () => ContainerController.Instance?.ToggleContainer(ContainerType.Chest));
            BindToggle(siloButton, () => ContainerController.Instance?.ToggleContainer(ContainerType.Silo));
            BindToggle(storageButton, () => ContainerController.Instance?.ToggleContainer(ContainerType.Storage));

            BindToggle(windmillButton, () =>
            {
                var ui = FindAnyObjectByType<ProductionUI>(FindObjectsInactive.Include);
                bool next = ui == null || !ui.IsOpen;
                GameEvents.TriggerWindowToggled("windmill_window", next);
            });

            BindToggle(greenhouseButton, () =>
            {
                var ui = FindAnyObjectByType<GreenhouseUI>(FindObjectsInactive.Include);
                if (ui != null) ui.Toggle();
                else GameEvents.TriggerWindowToggled("greenhouse_window", true);
            });

            BindToggle(houseSleepButton, () =>
            {
                var ui = FindAnyObjectByType<HouseSleepUI>(FindObjectsInactive.Include);
                if (ui != null) ui.Toggle();
                else GameEvents.TriggerWindowToggled("house_sleep_window", true);
            });

            BindToggle(merchantButton, () =>
            {
                var ui = FindAnyObjectByType<MerchantUI>(FindObjectsInactive.Include);
                bool next = ui == null || !ui.IsOpen;
                GameEvents.TriggerWindowToggled("merchant_window", next);
            });

            BindToggle(villagerButton, () =>
            {
                var ui = FindAnyObjectByType<VillagerOrderUI>(FindObjectsInactive.Include);
                bool next = ui == null || !ui.IsOpen;
                GameEvents.TriggerWindowToggled("villager_window", next);
            });
        }

        private static void BindToggle(Button btn, System.Action action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => action?.Invoke());
        }

        public void ToggleBar()
        {
            isExpanded = !isExpanded;
            ApplyExpandedState();
        }

        private void ApplyExpandedState()
        {
            if (buttonsContainer != null) buttonsContainer.SetActive(isExpanded);
            if (toggleBarLabel != null) toggleBarLabel.text = isExpanded ? "Cac Nha [An ▼]" : "Cac Nha [Mo ▲]";
        }
    }
}
