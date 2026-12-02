using FarmLife.AIChat;
using FarmLife.Containers;
using FarmLife.Core;
using FarmLife.Farming;
using FarmLife.Inventory;
using FarmLife.NPC;
using FarmLife.Production;
using FarmLife.Settings;
using FarmLife.TimeSystem;
using FarmLife.Trading;
using UnityEngine;

namespace FarmLife.HUD
{
    /// <summary>
    /// Always-active UI Window & Hotkey Router attached to UI_System / Canvas.
    /// Routes GameEvents.OnWindowToggled and hotkeys (I, M, V, Esc) to windows even when their GameObjects start inactive.
    /// </summary>
    public class FarmLifeWindowRouter : MonoBehaviour
    {
        public static FarmLifeWindowRouter Instance { get; private set; }

        private InventoryUI inventoryUI;
        private ProductionUI productionUI;
        private GreenhouseUI greenhouseUI;
        private HouseSleepUI houseSleepUI;
        private MerchantUI merchantUI;
        private VillagerOrderUI villagerUI;
        private NPCDialogueUI npcDialogueUI;
        private ContainerUI containerUI;
        private SettingsUI settingsUI;
        private AIChatUI aiChatUI;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnWindowToggled += RouteWindowToggle;
        }

        private void OnDisable()
        {
            GameEvents.OnWindowToggled -= RouteWindowToggle;
        }

        private void Update()
        {
            // Keep greenhouse pots growing even while the Greenhouse UI window is closed
            ResolveUIs();
            greenhouseUI?.TickGrowth(Time.deltaTime);

            if (PauseManager.Instance != null && PauseManager.Instance.IsPaused)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseAllModals();
                else if (Input.GetKeyDown(KeyCode.M) && merchantUI != null && merchantUI.IsOpen) merchantUI.Close();
                else if (Input.GetKeyDown(KeyCode.V) && villagerUI != null && villagerUI.IsOpen) villagerUI.Close();
                return;
            }

            if (Input.GetKeyDown(KeyCode.M) && merchantUI != null) merchantUI.Open();
            else if (Input.GetKeyDown(KeyCode.V) && villagerUI != null) villagerUI.Open();
        }

        private void ResolveUIs()
        {
            if (inventoryUI == null) inventoryUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (productionUI == null) productionUI = FindAnyObjectByType<ProductionUI>(FindObjectsInactive.Include);
            if (greenhouseUI == null) greenhouseUI = FindAnyObjectByType<GreenhouseUI>(FindObjectsInactive.Include);
            if (houseSleepUI == null) houseSleepUI = FindAnyObjectByType<HouseSleepUI>(FindObjectsInactive.Include);
            if (merchantUI == null) merchantUI = FindAnyObjectByType<MerchantUI>(FindObjectsInactive.Include);
            if (villagerUI == null) villagerUI = FindAnyObjectByType<VillagerOrderUI>(FindObjectsInactive.Include);
            if (npcDialogueUI == null) npcDialogueUI = FindAnyObjectByType<NPCDialogueUI>(FindObjectsInactive.Include);
            if (containerUI == null) containerUI = FindAnyObjectByType<ContainerUI>(FindObjectsInactive.Include);
            if (settingsUI == null) settingsUI = FindAnyObjectByType<SettingsUI>(FindObjectsInactive.Include);
            if (aiChatUI == null) aiChatUI = FindAnyObjectByType<AIChatUI>(FindObjectsInactive.Include);
        }

        private void RouteWindowToggle(string id, bool open)
        {
            ResolveUIs();
            switch (id)
            {
                case "inventory_window":
                    if (inventoryUI != null) { if (open) inventoryUI.Open(); else inventoryUI.Close(); }
                    break;
                case "windmill_window":
                    if (productionUI != null) { if (open) productionUI.Open(); else productionUI.Close(); }
                    break;
                case "greenhouse_window":
                    if (greenhouseUI != null) { if (open) greenhouseUI.Open(); else greenhouseUI.Close(); }
                    break;
                case "house_sleep_window":
                    if (houseSleepUI != null) { if (open) houseSleepUI.Open(); else houseSleepUI.Close(); }
                    break;
                case "merchant_window":
                    if (merchantUI != null) { if (open) merchantUI.Open(); else merchantUI.Close(); }
                    break;
                case "villager_window":
                    if (villagerUI != null) { if (open) villagerUI.Open(); else villagerUI.Close(); }
                    break;
                case "npc_chat_window":
                    if (npcDialogueUI != null) { if (open) npcDialogueUI.ShowEncounter("npc_merchant_lily", NpcRoleType.Merchant); else npcDialogueUI.Close(); }
                    break;
            }
        }

        public void CloseAllModals()
        {
            ResolveUIs();
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (productionUI != null && productionUI.IsOpen) productionUI.Close();
            if (greenhouseUI != null && greenhouseUI.IsOpen) greenhouseUI.Close();
            if (houseSleepUI != null && houseSleepUI.IsOpen) houseSleepUI.Close();
            if (merchantUI != null && merchantUI.IsOpen) merchantUI.Close();
            if (villagerUI != null && villagerUI.IsOpen) villagerUI.Close();
            if (npcDialogueUI != null && npcDialogueUI.IsOpen) npcDialogueUI.Close();
            if (containerUI != null && containerUI.IsOpen) ContainerController.Instance?.CloseContainer();
            if (settingsUI != null && settingsUI.IsOpen) settingsUI.Close();
        }
    }
}
