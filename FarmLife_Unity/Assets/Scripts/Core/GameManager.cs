using System;
using System.Threading.Tasks;
using FarmLife.AIChat;
using FarmLife.Containers;
using FarmLife.Core.Network;
using FarmLife.Farming;
using FarmLife.HUD;
using FarmLife.Inventory;
using FarmLife.NPC;
using FarmLife.Player;
using FarmLife.Production;
using FarmLife.Progression;
using FarmLife.Quests;
using FarmLife.Settings;
using FarmLife.Social;
using FarmLife.TimeSystem;
using FarmLife.Trading;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.EventSystems;

namespace FarmLife.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core Catalogs (Optional Inspector Overrides)")]
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private CropDatabase cropDatabase;

        // Feature Controllers
        public PlayerLevelController LevelController { get; private set; }
        public TimeController TimeCtrl { get; private set; }
        public EnergyController EnergyCtrl { get; private set; }
        public InventoryController InventoryCtrl { get; private set; }
        public ContainerController ContainerCtrl { get; private set; }
        public FarmingController FarmingCtrl { get; private set; }
        public ProductionController ProductionCtrl { get; private set; }
        public QuestController QuestCtrl { get; private set; }
        public AIChatController AiChatCtrl { get; private set; }
        public MerchantController MerchantCtrl { get; private set; }
        public VillagerOrderController VillagerCtrl { get; private set; }
        public NPCDialogueController NpcCtrl { get; private set; }
        public SocialController SocialCtrl { get; private set; }
        public SettingsController SettingsCtrl { get; private set; }
        public AnimalBarnController AnimalCtrl { get; private set; }
        public AreaUnlockService AreaUnlockSvc { get; private set; }
        public SaveService SaveSvc { get; private set; }

        private Coroutine rebindRoutine;
        private int sceneLoadGeneration;
        private bool sceneTransitionLoading;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeCoreSystems();
            InitializeFeatureControllers();
        }

        private async void Start()
        {
            BindSceneViewsAndUI();
            await InitializeSessionAsync();
        }

        private void OnDestroy()
        {
            GameEvents.OnTimeAdvanced -= HandleSpoilageOnTimeAdvance;
            GameEvents.OnDayChanged -= HandleDayChanged;
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Login") return;

            int generation = ++sceneLoadGeneration;
            if (rebindRoutine != null) StopCoroutine(rebindRoutine);
            rebindRoutine = StartCoroutine(RebindAfterSceneLoad(generation));
        }

        public void BeginSceneTransition()
        {
            sceneTransitionLoading = true;
        }

        public void CancelSceneTransition()
        {
            sceneTransitionLoading = false;
        }

        private IEnumerator RebindAfterSceneLoad(int generation)
        {
            yield return null;
            yield return new WaitForEndOfFrame();

            if (generation != sceneLoadGeneration) yield break;

            PauseManager.Instance?.ClearAllPauses();
            EnsureSingleEventSystem();
            BindSceneViewsAndUI();
            PlacePlayerAtSpawn();
            _ = FinishSceneTransitionAsync(generation);
            rebindRoutine = null;
        }

        private async Task FinishSceneTransitionAsync(int generation)
        {
            try
            {
                Task refreshTask = RefreshAfterSceneLoad(generation);
                Task completedTask = await Task.WhenAny(refreshTask, Task.Delay(5000));

                if (completedTask == refreshTask)
                {
                    await refreshTask;
                }
                else
                {
                    Debug.LogWarning(
                        "[GameManager] Refresh sau chuyển scene quá 5 giây; ẩn màn hình chờ để tránh khóa game.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameManager] Refresh sau chuyển scene lỗi: {ex.Message}");
            }

            if (generation != sceneLoadGeneration) return;
            if (!sceneTransitionLoading) return;

            sceneTransitionLoading = false;

            SessionLoadingScreen loading = SessionLoadingScreen.Instance;
            if (loading != null && loading.IsShowing)
            {
                await loading.FadeOutAndHideAsync(
                    fadeOutDuration: 0.35f,
                    minDisplayDuration: 0.45f);
            }
        }

        private static void EnsureSingleEventSystem()
        {
            var systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            EventSystem keep = null;

            foreach (var system in systems)
            {
                if (system.gameObject.activeInHierarchy)
                {
                    keep = system;
                    break;
                }
            }

            if (keep == null && systems.Length > 0) keep = systems[0];

            foreach (var system in systems)
            {
                if (system != keep) system.gameObject.SetActive(false);
            }

            if (keep != null) keep.gameObject.SetActive(true);
        }

        private async Task RefreshAfterSceneLoad(int generation)
        {
            FindUi<HUDController>()?.UpdateAll();
            FindUi<ContainerUI>()?.RefreshAll();

            if (!AuthManager.IsLoggedIn || AuthManager.IsOfflineMode) return;

            async Task Safe(Task task, string name)
            {
                try { await task; }
                catch (Exception ex) { Debug.LogWarning($"[GameManager] {name} failed: {ex.Message}"); }
            }

            await Task.WhenAll(
                Safe(LevelController.LoadFromBackendAsync(), "profile/wallet"),
                Safe(InventoryCtrl.Service.FetchInventoryAsync(), "inventory"),
                Safe(InventoryCtrl.Service.FetchContainersFromServerAsync(), "containers"),
                Safe(FarmingCtrl.Service.FetchMyFarmAsync(), "farm/plots")
            );

            if (generation != sceneLoadGeneration) return;

            FindUi<HUDController>()?.UpdateAll();
            FindUi<ContainerUI>()?.RefreshAll();
            FarmingCtrl.SyncPlotsFromServer();
        }

        private void PlacePlayerAtSpawn()
        {
            string spawnId = ScenePortal.ConsumePendingSpawnId();
            if (string.IsNullOrEmpty(spawnId)) return;
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player == null) return;
            foreach (var spawn in FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include))
            {
                if (spawn.SpawnId != spawnId) continue;
                player.transform.position = spawn.transform.position;
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.position = spawn.transform.position;
                    rb.linearVelocity = Vector2.zero;
                }
                return;
            }
        }

        private async Task InitializeSessionAsync()
        {
            bool isOnline = AuthManager.IsLoggedIn && !AuthManager.IsOfflineMode;
            SessionLoadingScreen loading = SessionLoadingScreen.Instance;

            if (isOnline)
            {
                loading = SessionLoadingScreen.EnsureExists();
                if (!loading.IsShowing)
                {
                    loading.ShowImmediate("Đang tải dữ liệu người chơi...");
                }
                else
                {
                    loading.SetStatus("Đang tải dữ liệu người chơi...");
                }

                bool ok = await SyncSessionFromBackendAsync();
                if (this == null || !Application.isPlaying) return;

                if (!ok)
                {
                    loading.ShowError(
                        "Không thể tải dữ liệu người chơi từ máy chủ. Vui lòng kiểm tra kết nối.",
                        onRetry: () => { _ = InitializeSessionAsync(); },
                        onOffline: () =>
                        {
                            StompClient.Instance?.ClearSubscriptions();
                            StompClient.Instance?.Disconnect();
                            AuthManager.EnterOfflineGuestMode(AuthManager.DisplayName);
                            LoadOfflineSession();
                            if (loading != null) _ = loading.FadeOutAndHideAsync();
                        },
                        onBackToLogin: () =>
                        {
                            StompClient.Instance?.ClearSubscriptions();
                            StompClient.Instance?.Disconnect();
                            AuthManager.ClearSession();
                            SessionLoadingScreen.Instance?.HideImmediate();
                            PauseManager.Instance?.ClearAllPauses();
                            Destroy(gameObject);
                            SceneManager.LoadScene("Login");
                        }
                    );
                    return;
                }

                loading.SetStatus("Hoàn tất!");
                await loading.FadeOutAndHideAsync();
            }
            else
            {
                LoadOfflineSession();
                if (loading != null && loading.IsShowing)
                {
                    loading.SetStatus("Hoàn tất!");
                    await loading.FadeOutAndHideAsync();
                }
            }
        }

        private void LoadOfflineSession()
        {
            if (!SaveSvc.LoadLocal(LevelController.Profile, LevelController.Wallet, TimeCtrl, InventoryCtrl, AreaUnlockSvc))
            {
                SeedOfflineStarterInventory();
            }
            GameEvents.TriggerSessionReady();
        }

        private void InitializeCoreSystems()
        {
            PauseManager.EnsureExists();
            AudioManager.EnsureExists();
            ApiClient.EnsureExists();
            StompClient.EnsureExists();
            TimeCtrl = TimeController.EnsureExists();
            if (FindAnyObjectByType<FarmLife.TimeSystem.DayNightLighting>(FindObjectsInactive.Include) == null)
            {
                var dnGo = new GameObject("DayNightCanvas");
                dnGo.AddComponent<FarmLife.TimeSystem.DayNightLighting>();
            }
            SaveSvc = new SaveService();
            AreaUnlockSvc = new AreaUnlockService();
            if (FindAnyObjectByType<FarmLife.HUD.FarmLifeWindowRouter>(FindObjectsInactive.Include) == null)
            {
                gameObject.AddComponent<FarmLife.HUD.FarmLifeWindowRouter>();
            }
        }

        private void InitializeFeatureControllers()
        {
            LevelController = GetOrAdd<PlayerLevelController>();
            LevelController.Bind(new PlayerProfile(AuthManager.DisplayName), new Wallet(500));

            EnergyCtrl = GetOrAdd<EnergyController>();
            EnergyCtrl.Bind(LevelController.Profile.Energy, LevelController.Wallet, TimeCtrl);

            InventoryCtrl = FindAnyObjectByType<InventoryController>() ?? GetOrAdd<InventoryController>();
            ContainerCtrl = FindAnyObjectByType<ContainerController>() ?? GetOrAdd<ContainerController>();
            ContainerCtrl.Bind(InventoryCtrl);

            FarmingCtrl = FindAnyObjectByType<FarmingController>() ?? GetOrAdd<FarmingController>();
            ProductionCtrl = FindAnyObjectByType<ProductionController>() ?? GetOrAdd<ProductionController>();
            ProductionCtrl.Bind(InventoryCtrl, EnergyCtrl);

            QuestCtrl = GetOrAdd<QuestController>();
            QuestCtrl.Bind(LevelController);

            AiChatCtrl = GetOrAdd<AIChatController>();
            MerchantCtrl = GetOrAdd<MerchantController>();
            MerchantCtrl.Bind(InventoryCtrl, LevelController);

            VillagerCtrl = GetOrAdd<VillagerOrderController>();
            VillagerCtrl.Bind(InventoryCtrl, LevelController, MerchantCtrl.Service);

            NpcCtrl = GetOrAdd<NPCDialogueController>();
            NpcCtrl.Bind(QuestCtrl.Service);

            SocialCtrl = GetOrAdd<SocialController>();
            SettingsCtrl = GetOrAdd<SettingsController>();
            AnimalCtrl = GetOrAdd<AnimalBarnController>();

            GameEvents.OnTimeAdvanced += HandleSpoilageOnTimeAdvance;
            GameEvents.OnDayChanged += HandleDayChanged;
        }

        private void HandleDayChanged(int day, Season season, int year) => AutoSaveIfEnabled();

        private T GetOrAdd<T>() where T : Component => GetComponent<T>() ?? gameObject.AddComponent<T>();

        private static T FindUi<T>() where T : Component
        {
            var all = FindObjectsByType<T>(FindObjectsInactive.Include);

            foreach (var item in all)
            {
                if (item.gameObject.scene.name == "DontDestroyOnLoad")
                    return item;
            }

            foreach (var item in all)
            {
                if (item.gameObject.activeInHierarchy)
                    return item;
            }

            return all.Length > 0 ? all[0] : null;
        }

        public void BindSceneViewsAndUI()
        {
            // Player
            var move = FindAnyObjectByType<PlayerMovement>();
            if (move != null)
            {
                move.BindProfile(LevelController.Profile);
                SettingsCtrl.Bind(move);
            }

            if (FarmingCtrl == null)
                FarmingCtrl = FindAnyObjectByType<FarmingController>();

            var toolCtrl = FindAnyObjectByType<PlayerToolController>();
            if (toolCtrl != null) toolCtrl.Bind(FarmingCtrl, InventoryCtrl, EnergyCtrl);

            var interaction = FindAnyObjectByType<PlayerInteraction>();
            if (interaction != null)
            {
                FindAnyObjectByType<WorldInteractPromptUI>(FindObjectsInactive.Include)?.Bind(interaction);
            }

            // World objects
            FarmingCtrl.RegisterScenePlots();

            foreach (var w in FindObjectsByType<WindmillView>(FindObjectsInactive.Include))
                w.Bind(ProductionCtrl);

            foreach (var b in FindObjectsByType<SleepInteractable>(FindObjectsInactive.Include))
                b.Bind(EnergyCtrl);

            foreach (var a in FindObjectsByType<AreaBoundaryView>(FindObjectsInactive.Include))
                a.BindServices(AreaUnlockSvc, LevelController.Wallet, LevelController.Profile);

            // UIs
            foreach (var dh in FindObjectsByType<ItemDragHandler>(FindObjectsInactive.Include))
            {
                if (dh.gameObject.scene.name == "DontDestroyOnLoad")
                    dh.RegisterOverlayIfNeeded();
            }
            FindUi<HUDController>()?.Bind(LevelController.Profile, LevelController.Wallet, TimeCtrl);
            FindUi<HotbarUI>()?.Bind(InventoryCtrl);
            FindUi<InventoryUI>()?.Bind(InventoryCtrl);
            FindUi<MailboxUI>()?.Bind(InventoryCtrl.Service);
            FindUi<ContainerUI>()?.Bind(ContainerCtrl);
            foreach (var pv in FindObjectsByType<ContainerPanelView>(FindObjectsInactive.Include))
            {
                if (pv.gameObject.scene.name == "DontDestroyOnLoad")
                    pv.WireButtons();
            }
            FindUi<GreenhouseUI>()?.Bind(InventoryCtrl, FarmingCtrl, EnergyCtrl);
            FindUi<HouseSleepUI>()?.Bind(EnergyCtrl);
            FindUi<ProductionUI>()?.Bind(ProductionCtrl, InventoryCtrl);
            FindUi<QuestUI>()?.Bind(QuestCtrl);
            FindUi<AIChatUI>()?.Bind(AiChatCtrl, LevelController.Profile);
            FindUi<MerchantUI>()?.Bind(MerchantCtrl, InventoryCtrl, LevelController);
            FindUi<VillagerOrderUI>()?.Bind(VillagerCtrl, InventoryCtrl);
            FindUi<MarketBoardUI>()?.Bind(MerchantCtrl.Service);
            FindUi<NPCDialogueUI>()?.Bind(NpcCtrl);
            FindUi<NpcVisitorManager>()?.Bind(MerchantCtrl.Service, VillagerCtrl);
            FindUi<SocialHubUI>()?.Bind(SocialCtrl);
            FindUi<AnimalBarnUI>()?.Bind(AnimalCtrl);
            FindUi<SettingsUI>()?.Bind(SettingsCtrl, SaveLocalSnapshot, LoadLocalSnapshot);
            FindUi<BuildingQuickBarUI>()?.BindAllButtons();
        }

        public async Task<bool> SyncSessionFromBackendAsync()
        {
            try
            {
                SessionLoadingScreen.Instance?.SetStatus("Đang kết nối máy chủ...");
                StompClient.Instance.Connect();
                InventoryCtrl.Service.RegisterRealtimeHandlers();
                FarmingCtrl.Service.RegisterRealtimeHandlers();
                MerchantCtrl.Service.RegisterRealtimeHandlers();

                await InventoryCtrl.Service.FetchCatalogAsync();
                if (this == null || !Application.isPlaying) return false;

                SessionLoadingScreen.Instance?.SetStatus("Đang tải hồ sơ, túi đồ & nông trại...");
                var levelTask = LevelController.LoadFromBackendAsync();
                var energyTask = EnergyCtrl.SyncFromBackendAsync();
                var invTask = InventoryCtrl.Service.FetchInventoryAsync();
                var mailTask = InventoryCtrl.Service.FetchMailboxAsync();
                var farmTask = FarmingCtrl.Service.FetchMyFarmAsync();
                var questTask = QuestCtrl.Service.RefreshQuestsAsync();
                var settingsTask = SettingsCtrl.LoadFromBackendAsync();

                await Task.WhenAll(levelTask, energyTask, invTask, mailTask, farmTask, questTask, settingsTask);
                if (this == null || !Application.isPlaying) return false;

                if (FarmingCtrl.Service.ActiveFarm != null)
                {
                    TimeCtrl.SyncFarmSeasonAndWeather(FarmingCtrl.Service.ActiveFarm.Season, FarmingCtrl.Service.ActiveFarm.Weather);
                }

                SessionLoadingScreen.Instance?.SetStatus("Đang đồng bộ kho, máy chế biến & chợ...");
                await Task.WhenAll(
                    InventoryCtrl.Service.FetchContainersFromServerAsync(),
                    ProductionCtrl.Service.LoadMachineAndQueueAsync(),
                    MerchantCtrl.RefreshMarketPricesAsync(),
                    VillagerCtrl.RefreshOrdersAsync()
                );
                if (this == null || !Application.isPlaying) return false;

                bool coreLoaded = levelTask.Result && invTask.Result && farmTask.Result != null;
                if (!coreLoaded)
                {
                    Debug.LogWarning($"[GameManager] Core backend sync incomplete (profile={levelTask.Result}, inventory={invTask.Result}, farm={farmTask.Result != null}).");
                    return false;
                }

                ProductionCtrl.SyncFromServer();
                FarmingCtrl.SyncPlotsFromServer();
                GameEvents.TriggerSessionReady();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameManager] SyncSessionFromBackendAsync failed: {ex}");
                return false;
            }
        }

        private void SeedOfflineStarterInventory()
        {
            InventoryCtrl.AddItemToBackpack("tool_hoe", 1, out _);
            InventoryCtrl.AddItemToBackpack("tool_watering_can", 1, out _);
            InventoryCtrl.AddItemToBackpack("tool_sickle", 1, out _);
            InventoryCtrl.AddItemToBackpack("seed_wheat", 10, out _);
            InventoryCtrl.AddItemToBackpack("seed_carrot", 6, out _);
            InventoryCtrl.AddItemToBackpack("seed_pumpkin", 4, out _);
            InventoryCtrl.AddItemToBackpack("crop_wheat", 4, out _);
            InventoryCtrl.AddItemToBackpack("crop_carrot", 2, out _);
        }

        private void HandleSpoilageOnTimeAdvance(int m, int h, int d, Season s, int y, WeatherType w)
        {
            InventoryCtrl?.AdvanceSpoilageTick(1);
        }

        private void AutoSaveIfEnabled()
        {
            if (SettingsCtrl != null && SettingsCtrl.AutoSaveEnabled) SaveLocalSnapshot();
        }

        public void SaveLocalSnapshot()
        {
            SaveSvc?.SaveLocal(LevelController.Profile, LevelController.Wallet, TimeCtrl, InventoryCtrl.Service, AreaUnlockSvc);
            SettingsCtrl?.MarkSavedNow(DateTime.Now.ToString("HH:mm"));
            GameEvents.TriggerNotification("Lưu dữ liệu", "Đã lưu tiến trình nông trại.");
        }

        public void LoadLocalSnapshot()
        {
            if (SaveSvc != null && SaveSvc.LoadLocal(LevelController.Profile, LevelController.Wallet, TimeCtrl, InventoryCtrl, AreaUnlockSvc))
            {
                GameEvents.TriggerSessionReady();
                GameEvents.TriggerContainerChanged(GameConstants.CONTAINER_BACKPACK);
                GameEvents.TriggerNotification("Tải dữ liệu", "Đã khôi phục tiến trình.");
            }
        }
    }
}
