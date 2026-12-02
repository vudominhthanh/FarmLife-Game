#if UNITY_EDITOR
using System.Collections.Generic;
using FarmLife.AIChat;
using FarmLife.Auth;
using FarmLife.Containers;
using FarmLife.Core;
using FarmLife.Farming;
using FarmLife.HUD;
using FarmLife.Inventory;
using FarmLife.NPC;
using FarmLife.Player;
using FarmLife.Production;
using FarmLife.Quests;
using FarmLife.Settings;
using FarmLife.TimeSystem;
using FarmLife.Trading;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLife.Editor
{
    /// <summary>
    /// Complete 1-Click Scene, Prefab, Database & Building UI Wiring Tool for FarmLife V6.1 (Login.unity & Home.unity).
    /// </summary>
    public static class FarmLifeSceneWiringTool
    {
        private const string LoginScenePath = "Assets/Scenes/Login.unity";
        private const string HomeScenePath = "Assets/Scenes/Home.unity";
        private const string SpritePackRoot = "Assets/Sprites/Sprout Lands - Sprites - Basic pack/Sprout Lands - Sprites - Basic pack/";

        // Legacy auto-prompt disabled so user UI customizations are never overwritten on editor load.
        // Use FarmLife/Setup Current Edited Scenes (Preserve UI) in FarmLifeUiPreservingSetupTool.cs instead.
        private static void CheckPromptSetupOncePerSession()
        {
        }

        private static bool HasScriptGuid(string yamlText, string scriptNameNoExt)
        {
            string[] guids = AssetDatabase.FindAssets($"{scriptNameNoExt} t:MonoScript");
            foreach (string g in guids)
            {
                if (yamlText.Contains(g)) return true;
            }
            return false;
        }

        [MenuItem("FarmLife/Legacy Overwrite Layout/Setup Complete Login & Home Scenes (Overwrites Rects)")]
        public static void SetupCompleteLoginAndHome()
        {
            ConfigureBuildSettings();
            EnsureResourceDatabases();
            EnsurePrefabsFixedAndCreated();

            if (System.IO.File.Exists(LoginScenePath))
            {
                var loginScene = EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Single);
                WireLoginScene();
                EditorSceneManager.SaveScene(loginScene);
            }

            if (System.IO.File.Exists(HomeScenePath))
            {
                var homeScene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
                WireGameplayScene();
                EditorSceneManager.SaveScene(homeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[FarmLife] 1-Click setup & save complete for Login.unity, Home.unity, Prefabs & Databases!");
        }

        [MenuItem("FarmLife/Legacy Overwrite Layout/Configure Build Settings")]
        public static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            string[] paths = { LoginScenePath, HomeScenePath };

            foreach (var p in paths)
            {
                if (System.IO.File.Exists(p))
                {
                    scenes.Add(new EditorBuildSettingsScene(p, true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[FarmLife] Configured {scenes.Count} scenes in EditorBuildSettings (Login -> Home).");
        }

        [MenuItem("FarmLife/Legacy Overwrite Layout/Auto-Wire Feature Components (Overwrites Rects)")]
        public static void WireActiveScene()
        {
            EnsureResourceDatabases();
            EnsurePrefabsFixedAndCreated();
            var scene = SceneManager.GetActiveScene();
            if (scene.name == "Login") WireLoginScene();
            else WireGameplayScene();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FarmLife] Auto-wiring complete for scene '{scene.name}'. Press Ctrl+S to save.");
        }

        [MenuItem("FarmLife/Rebuild Item & Crop Sprite Databases")]
        public static void EnsureResourceDatabases()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Items");
            EnsureFolder("Assets/Data/Crops");

            var tools = LoadSprites(SpritePackRoot + "Objects/Basic_tools_and_meterials.png");
            var plants = LoadSprites(SpritePackRoot + "Objects/Basic_Plants.png");
            var eggs = LoadSprites(SpritePackRoot + "Objects/Egg_item.png");
            var milk = LoadSprites(SpritePackRoot + "Objects/Simple_Milk_and_grass_item.png");

            Sprite GetS(Sprite[] arr, int idx) => arr != null && arr.Length > 0 ? arr[Mathf.Clamp(idx, 0, arr.Length - 1)] : null;

            var itemDefs = new List<ItemDefinition>
            {
                CreateOrUpdateItem("tool_hoe", "Cuoc dat", "Dung de xoi dat trong cay", "Trang bi khoi dau", ItemType.Tool, ToolType.Hoe, false, 1, false, true, 0, 0, GetS(tools, 2)),
                CreateOrUpdateItem("tool_watering_can", "Binh tuoi nuoc", "Dung de tuoi am o dat", "Trang bi khoi dau", ItemType.Tool, ToolType.WateringCan, false, 1, false, true, 0, 0, GetS(tools, 0)),
                CreateOrUpdateItem("tool_sickle", "Liem thu hoach", "Dung de thu hoach & don cay heo", "Trang bi khoi dau", ItemType.Tool, ToolType.Sickle, false, 1, false, true, 0, 0, GetS(tools, 1)),

                CreateOrUpdateItem("seed_wheat", "Hat giong Lua mi", "Trong mua Xuan/Ha/Thu", "Cua hang Thuong Nhan", ItemType.Seed, ToolType.None, true, 999, false, true, 10, 5, GetS(plants, 0)),
                CreateOrUpdateItem("seed_carrot", "Hat giong Ca rot", "Trong quanh nam (tru Dong)", "Cua hang Thuong Nhan", ItemType.Seed, ToolType.None, true, 999, false, true, 15, 8, GetS(plants, 6)),
                CreateOrUpdateItem("seed_corn", "Hat giong Ngo", "Thu hoach nhieu lan", "Cua hang Thuong Nhan", ItemType.Seed, ToolType.None, true, 999, false, true, 20, 10, GetS(plants, 1)),
                CreateOrUpdateItem("seed_tomato", "Hat giong Ca chua", "Trong mua Xuan/Ha", "Cua hang Thuong Nhan", ItemType.Seed, ToolType.None, true, 999, false, true, 25, 12, GetS(plants, 7)),
                CreateOrUpdateItem("seed_pumpkin", "Hat giong Bi ngo", "Gia tri cao mua Thu", "Cua hang Thuong Nhan", ItemType.Seed, ToolType.None, true, 999, false, true, 35, 18, GetS(plants, 2)),
                CreateOrUpdateItem("seed_strawberry", "Hat giong Dau tay", "Cay quy cho qua ngot", "Cua hang Thuong Nhan", ItemType.Seed, ToolType.None, true, 999, false, true, 50, 25, GetS(plants, 8)),

                CreateOrUpdateItem("crop_wheat", "Lua mi vang", "Co the xay thanh Bot mi tai Coi Xay Gio", "Thu hoach nong trai", ItemType.Crop, ToolType.None, true, 999, true, false, 30, 25, GetS(plants, 5)),
                CreateOrUpdateItem("crop_carrot", "Ca rot tuoi", "Nong san tuoi ngon", "Thu hoach nong trai", ItemType.Crop, ToolType.None, true, 999, true, false, 45, 35, GetS(plants, 11)),
                CreateOrUpdateItem("crop_corn", "Bap ngo ngot", "Dung xay Bot ngo hoac ban cho Dan lang", "Thu hoach nong trai", ItemType.Crop, ToolType.None, true, 999, true, false, 55, 45, GetS(plants, 4)),
                CreateOrUpdateItem("crop_tomato", "Ca chua chin", "Nong san sach", "Thu hoach nong trai", ItemType.Crop, ToolType.None, true, 999, true, false, 65, 55, GetS(plants, 10)),
                CreateOrUpdateItem("crop_pumpkin", "Bi ngo khong lo", "Nguyen lieu lam Banh mi bi ngo", "Thu hoach nong trai", ItemType.Crop, ToolType.None, true, 999, true, false, 100, 85, GetS(plants, 3)),
                CreateOrUpdateItem("crop_strawberry", "Dau tay mong", "Nong san gia tri cao", "Thu hoach nong trai", ItemType.Crop, ToolType.None, true, 999, true, false, 140, 120, GetS(plants, 9)),

                CreateOrUpdateItem("item_flour", "Bot mi tinh khiet", "Che bien tai Coi Xay Gio", "Coi Xay Gio", ItemType.Processed, ToolType.None, true, 999, false, true, 90, 75, GetS(tools, 4)),
                CreateOrUpdateItem("item_cornmeal", "Bot ngo min", "Che bien tai Coi Xay Gio", "Coi Xay Gio", ItemType.Processed, ToolType.None, true, 999, false, true, 125, 110, GetS(tools, 5)),
                CreateOrUpdateItem("item_animal_feed", "Thuc an gia suc", "Che bien tai Coi Xay Gio", "Coi Xay Gio", ItemType.Processed, ToolType.None, true, 999, false, true, 50, 40, GetS(milk, 2)),
                CreateOrUpdateItem("item_pumpkin_bread", "Banh mi bi ngo", "Hoi +35 Nang luong khi an", "Coi Xay Gio", ItemType.Consumable, ToolType.None, true, 99, false, true, 210, 180, GetS(tools, 3), 35f),
                CreateOrUpdateItem("product_egg", "Trung ga tuoi", "Hoi +10 Nang luong", "Chan nuoi", ItemType.AnimalProduct, ToolType.None, true, 99, false, true, 40, 30, GetS(eggs, 0), 10f),
                CreateOrUpdateItem("product_milk", "Sua bo tuoi", "Hoi +15 Nang luong", "Chan nuoi", ItemType.AnimalProduct, ToolType.None, true, 99, false, true, 55, 45, GetS(milk, 0), 15f),
            };

            var itemDbPath = "Assets/Resources/ItemDatabase.asset";
            var itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(itemDbPath);
            if (itemDb == null)
            {
                itemDb = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(itemDb, itemDbPath);
            }
            var itemDbSo = new SerializedObject(itemDb);
            var listProp = itemDbSo.FindProperty("items");
            listProp.ClearArray();
            for (int i = 0; i < itemDefs.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = itemDefs[i];
            }
            itemDbSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(itemDb);

            ItemDefinition FindDef(string code) => itemDefs.Find(d => d.ItemCode == code);
            Sprite[] wheatStages = { GetS(plants, 1), GetS(plants, 2), GetS(plants, 3), GetS(plants, 5) };
            Sprite[] carrotStages = { GetS(plants, 7), GetS(plants, 8), GetS(plants, 9), GetS(plants, 11) };

            var cropDefs = new List<CropData>
            {
                CreateOrUpdateCrop("crop_wheat", "Lua mi vang", FindDef("seed_wheat"), FindDef("crop_wheat"), new[] { 10, 15, 20 }, 2, 3, false, wheatStages),
                CreateOrUpdateCrop("crop_carrot", "Ca rot tuoi", FindDef("seed_carrot"), FindDef("crop_carrot"), new[] { 12, 18, 25 }, 2, 3, false, carrotStages),
                CreateOrUpdateCrop("crop_corn", "Bap ngo ngot", FindDef("seed_corn"), FindDef("crop_corn"), new[] { 15, 20, 30 }, 2, 4, true, wheatStages),
                CreateOrUpdateCrop("crop_tomato", "Ca chua chin", FindDef("seed_tomato"), FindDef("crop_tomato"), new[] { 15, 25, 30 }, 2, 4, true, carrotStages),
                CreateOrUpdateCrop("crop_pumpkin", "Bi ngo khong lo", FindDef("seed_pumpkin"), FindDef("crop_pumpkin"), new[] { 20, 30, 40 }, 1, 2, false, wheatStages),
                CreateOrUpdateCrop("crop_strawberry", "Dau tay mong", FindDef("seed_strawberry"), FindDef("crop_strawberry"), new[] { 20, 30, 45 }, 2, 4, true, carrotStages),
            };

            var cropDbPath = "Assets/Resources/CropDatabase.asset";
            var cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(cropDbPath);
            if (cropDb == null)
            {
                cropDb = ScriptableObject.CreateInstance<CropDatabase>();
                AssetDatabase.CreateAsset(cropDb, cropDbPath);
            }
            var cropDbSo = new SerializedObject(cropDb);
            var cropsProp = cropDbSo.FindProperty("allCrops");
            cropsProp.ClearArray();
            for (int i = 0; i < cropDefs.Count; i++)
            {
                cropsProp.InsertArrayElementAtIndex(i);
                cropsProp.GetArrayElementAtIndex(i).objectReferenceValue = cropDefs[i];
            }
            cropDbSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(cropDb);
        }

        private static ItemDefinition CreateOrUpdateItem(string code, string disp, string desc, string source,
            ItemType cat, ToolType tool, bool stackable, int maxStack, bool silo, bool storage, long buy, long sell, Sprite icon, float energy = 0f)
        {
            string path = $"Assets/Data/Items/{code}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }
            var so = new SerializedObject(asset);
            SetStr(so, "itemCode", code);
            SetStr(so, "displayName", disp);
            SetStr(so, "description", desc);
            SetStr(so, "sourceDescription", source);
            SetRef(so, "icon", icon);
            SetEnum(so, "category", (int)cat);
            SetEnum(so, "toolType", (int)tool);
            SetBool(so, "isStackable", stackable);
            SetInt(so, "maxStack", maxStack);
            SetBool(so, "isAllowedInSilo", silo);
            SetBool(so, "isAllowedInStorage", storage);
            SetLong(so, "baseBuyPrice", buy);
            SetLong(so, "baseSellPrice", sell);
            SetInt(so, "requiredLevelToBuy", 1);
            SetFloat(so, "energyRestore", energy);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CropData CreateOrUpdateCrop(string code, string disp, ItemDefinition seed, ItemDefinition harvest,
            int[] durations, int minY, int maxY, bool regrow, Sprite[] stages)
        {
            string path = $"Assets/Data/Crops/{code}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<CropData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CropData>();
                AssetDatabase.CreateAsset(asset, path);
            }
            var so = new SerializedObject(asset);
            SetStr(so, "cropCode", code);
            SetStr(so, "displayName", disp);
            SetRef(so, "seedItem", seed);
            SetRef(so, "harvestItem", harvest);
            SetStr(so, "seedItemCode", seed != null ? seed.ItemCode : code.Replace("crop_", "seed_"));
            SetStr(so, "harvestItemCode", harvest != null ? harvest.ItemCode : code);
            SetInt(so, "minYield", minY);
            SetInt(so, "maxYield", maxY);
            SetLong(so, "harvestXP", 15);
            SetBool(so, "canGrowInGreenhouse", true);
            SetBool(so, "regrowAfterHarvest", regrow);

            var durProp = so.FindProperty("stageDurationsInMinutes");
            if (durProp != null)
            {
                durProp.ClearArray();
                for (int i = 0; i < durations.Length; i++)
                {
                    durProp.InsertArrayElementAtIndex(i);
                    durProp.GetArrayElementAtIndex(i).intValue = durations[i];
                }
            }

            if (stages != null && stages.Length > 0)
            {
                var stProp = so.FindProperty("stageSprites");
                if (stProp != null)
                {
                    stProp.ClearArray();
                    for (int i = 0; i < stages.Length; i++)
                    {
                        stProp.InsertArrayElementAtIndex(i);
                        stProp.GetArrayElementAtIndex(i).objectReferenceValue = stages[i];
                    }
                }
                SetRef(so, "readySprite", stages[stages.Length - 1]);
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // ==================== LOGIN SCENE WIRING ====================

        private static void WireLoginScene()
        {
            RemoveAllMissingScriptsInActiveScene();
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            var ctrl = canvas.GetComponent<LoginController>() ?? canvas.AddComponent<LoginController>();
            var ui = canvas.GetComponent<LoginUI>() ?? canvas.AddComponent<LoginUI>();

            var timeText = FindInactive("Timetext");
            if (timeText != null && timeText.GetComponent<LoginClockUI>() == null)
            {
                timeText.AddComponent<LoginClockUI>();
            }

            var playBtnGo = FindInactive("PlayBtn");
            Button playBtn = playBtnGo != null ? EnsureButtonOnGraphic(playBtnGo) : null;
            if (playBtnGo != null) playBtnGo.SetActive(true);

            var loginForm = FindInactive("LoginForm");
            var registerForm = FindInactive("RegisterForm");

            TMP_InputField loginUser = null, loginPass = null, regUser = null, regPass = null;
            Button loginSubmit = null, toRegBtn = null, regSubmit = null, backLoginBtn = null, offlineBtn = null;
            TMP_Text statusTxt = null;

            if (loginForm != null)
            {
                var uContainer = FindChild(loginForm, "Username");
                var pContainer = FindChild(loginForm, "Password");
                DisableChildImageRaycasts(uContainer, "UsernameText");
                DisableChildImageRaycasts(pContainer, "Pwd");

                loginUser = EnsureInputField(uContainer, "UsernameInput", "Nhap username...", false);
                loginPass = EnsureInputField(pContainer, "PasswordInput", "Nhap mat khau...", true);

                var btnSuccess = FindChild(loginForm, "BtnSuccess");
                if (btnSuccess != null) loginSubmit = EnsureButtonOnGraphic(btnSuccess);

                var regTxtGo = FindChild(loginForm, "RegisterText");
                if (regTxtGo != null) toRegBtn = EnsureButtonOnGraphic(regTxtGo);

                offlineBtn = EnsureChildButton(loginForm.transform, "OfflineBtn", "Choi Offline",
                    new Vector2(0f, -155f), new Vector2(180f, 38f), new Color(0.24f, 0.42f, 0.32f, 0.96f));
                statusTxt = EnsureChildText(loginForm.transform, "StatusText", "", 16f, new Vector2(0f, -202f), new Vector2(400f, 34f));
                loginForm.SetActive(false);
            }
            else
            {
                loginSubmit = playBtn;
            }

            if (registerForm != null)
            {
                var uContainer = FindChild(registerForm, "Username");
                var pContainer = FindChild(registerForm, "Password");
                DisableChildImageRaycasts(uContainer, "UsernameText");
                DisableChildImageRaycasts(pContainer, "Pwd");

                regUser = EnsureInputField(uContainer, "RegUsernameInput", "Username moi...", false);
                regPass = EnsureInputField(pContainer, "RegPasswordInput", "Mat khau moi...", true);

                var btnSuccess = FindChild(registerForm, "BtnSuccess");
                if (btnSuccess != null) regSubmit = EnsureButtonOnGraphic(btnSuccess);

                var logTxtGo = FindChild(registerForm, "LoginText");
                if (logTxtGo != null) backLoginBtn = EnsureButtonOnGraphic(logTxtGo);
                registerForm.SetActive(false);
            }

            var so = new SerializedObject(ui);
            SetRef(so, "loginController", ctrl);
            SetRef(so, "playEntryButton", playBtn);
            SetRef(so, "loginFormRoot", loginForm);
            SetRef(so, "usernameInput", loginUser);
            SetRef(so, "passwordInput", loginPass);
            SetRef(so, "loginButton", loginSubmit);
            SetRef(so, "playOfflineButton", offlineBtn);
            SetRef(so, "registerGroup", registerForm);
            SetRef(so, "regUsernameInput", regUser);
            SetRef(so, "regPasswordInput", regPass);
            SetRef(so, "toggleRegisterButton", toRegBtn);
            SetRef(so, "backToLoginButton", backLoginBtn);
            SetRef(so, "submitRegisterButton", regSubmit);
            if (statusTxt != null) SetRef(so, "statusText", statusTxt);
            so.ApplyModifiedProperties();
        }

        private static void DisableChildImageRaycasts(GameObject parent, string childName)
        {
            var c = FindChild(parent, childName);
            if (c == null) return;
            foreach (var g in c.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        }

        // ==================== HOME SCENE WIRING ====================

        private static void WireGameplayScene()
        {
            RemoveAllMissingScriptsInActiveScene();

            var gmGo = GameObject.Find("GameManager") ?? new GameObject("GameManager");
            var gm = gmGo.GetComponent<GameManager>() ?? gmGo.AddComponent<GameManager>();
            var gmSo = new SerializedObject(gm);
            var itemDb = Resources.Load<ItemDatabase>("ItemDatabase");
            var cropDb = Resources.Load<CropDatabase>("CropDatabase");
            if (itemDb != null) SetRef(gmSo, "itemDatabase", itemDb);
            if (cropDb != null) SetRef(gmSo, "cropDatabase", cropDb);
            gmSo.ApplyModifiedProperties();

            // 1. Player & Tools
            var playerGo = FindInactive("Movement");
            if (playerGo != null)
            {
                playerGo.tag = "Player";
                if (playerGo.GetComponent<PlayerInteraction>() == null) playerGo.AddComponent<PlayerInteraction>();
                if (playerGo.GetComponent<PlayerToolController>() == null) playerGo.AddComponent<PlayerToolController>();
                if (playerGo.GetComponent<FarmingController>() == null) playerGo.AddComponent<FarmingController>();
            }

            // 2. HUD on LevelBar
            WireHudLevelBar();

            // 3. Settings on setting / Setting_UI (Complete Sliders, Toggles, Save/Load, Logout, Quit)
            WireSettingsPanel();

            // 4. QuestBar (Left SideDrawer) & ChatBar (Right SideDrawer)
            WireQuestAndChatDrawers();

            // 5. Notification Banner
            WireNotificationBanner();

            // 6. DragIcon & DropDragManager
            WireDragAndDrop(gmGo);

            // 7. Hotbar (Slot_UI / Hotbar_UI) & Backpack InventoryPanel
            WireHotbar();
            WireInventoryPanel();

            // 8. ContainerUI + Direct ContainerPanelViews (Chest_UI, Silo, Storage)
            WireChestAndContainers();

            // 9. Windmills (ProductionUI + world WindmillView)
            WireWindmill();

            // 10. Greenhouse (GeenHouser -> GreenhouseUI + world greenhouse -> GreenhouseInteractable)
            WireGreenhouse();

            // 11. World Containers & Player_House (Sleep UI)
            WireWorldContainer("silo", ContainerType.Silo);
            WireWorldContainer("storage", ContainerType.Storage);
            WireWorldContainer("Chest", ContainerType.Chest);
            WireSleepHouse();

            // 12. NPC Panels & World NPCs
            WireNpcPanels();
            EnsureWorldNpcs();

            // 13. World Interact Prompt & Building Quick-Toggle Dock
            WireWorldInteractPrompt();
            WireBuildingQuickBar();

            // 14. Starter CropPlots under Grid/Plot
            EnsureStarterPlots();

            // Keep DragIcon on top of all UI panels & ensure active WindowRouter on UI_System/Canvas
            var uiSys = FindInactive("UI_System") ?? GameObject.Find("Canvas");
            if (uiSys != null && uiSys.GetComponent<FarmLifeWindowRouter>() == null)
            {
                uiSys.AddComponent<FarmLifeWindowRouter>();
            }
            var dragIcon = FindInactive("DragIcon");
            if (dragIcon != null) dragIcon.transform.SetAsLastSibling();
        }

        private static void WireHudLevelBar()
        {
            var levelBar = FindInactive("LevelBar");
            if (levelBar == null) return;

            levelBar.SetActive(true);
            var avtGo = FindChild(levelBar, "AvtImage");
            if (avtGo != null) avtGo.SetActive(true);

            var energyImg = FindChildComponent<Image>(levelBar, "EnergyBar");
            if (energyImg != null && energyImg.sprite != null)
            {
                energyImg.type = Image.Type.Filled;
                energyImg.fillMethod = Image.FillMethod.Horizontal;
            }

            var xpTxt = EnsureChildText(levelBar.transform, "XPText", "0%", 12f, new Vector2(0f, -40f), new Vector2(180f, 20f));
            var energyTxt = EnsureChildText(levelBar.transform, "EnergyText", "100/100", 12f, new Vector2(60f, -20f), new Vector2(100f, 20f));
            var clockTxt = EnsureChildText(levelBar.transform, "ClockText", "06:00 AM", 15f, new Vector2(220f, 12f), new Vector2(130f, 24f));
            var dateTxt = EnsureChildText(levelBar.transform, "DateText", "Mua Xuan - N1", 13f, new Vector2(220f, -12f), new Vector2(170f, 22f));
            var weatherTxt = EnsureChildText(levelBar.transform, "WeatherText", "Nang", 13f, new Vector2(220f, -34f), new Vector2(120f, 20f));

            var hud = levelBar.GetComponent<HUDController>() ?? levelBar.AddComponent<HUDController>();
            var so = new SerializedObject(hud);
            SetRef(so, "avatarImage", FindChildComponent<Image>(levelBar, "AvtImage"));
            SetRef(so, "playerNameText", FindChildComponent<TMP_Text>(levelBar, "NameText"));
            SetRef(so, "levelText", FindChildComponent<TMP_Text>(levelBar, "LevelText"));
            SetRef(so, "xpPercentText", xpTxt);
            SetRef(so, "coinsText", FindChildComponent<TMP_Text>(levelBar, "CoinText"));
            SetRef(so, "energyFillImage", energyImg);
            SetRef(so, "energyText", energyTxt);
            SetRef(so, "timeClockText", clockTxt);
            SetRef(so, "dateText", dateTxt);
            SetRef(so, "weatherText", weatherTxt);
            so.ApplyModifiedProperties();
        }

        private static void WireSettingsPanel()
        {
            var settingTrigger = FindInactive("setting");
            var settingPanel = FindInactive("Setting_UI");
            if (settingTrigger == null && settingPanel == null) return;

            if (settingTrigger != null) settingTrigger.SetActive(true);
            var host = settingTrigger != null ? settingTrigger : settingPanel;
            var settingsUI = host.GetComponent<SettingsUI>() ?? host.AddComponent<SettingsUI>();
            var triggerBtn = settingTrigger != null ? EnsureButtonOnGraphic(settingTrigger) : null;
            var panelTarget = settingPanel != null ? settingPanel : host;

            BuildMissingSettingsControls(panelTarget, settingsUI);

            var so = new SerializedObject(settingsUI);
            SetRef(so, "openSettingsButton", triggerBtn);
            SetRef(so, "windowRoot", panelTarget);
            so.ApplyModifiedProperties();
            if (settingPanel != null && settingPanel != host) settingPanel.SetActive(false);
        }

        private static void BuildMissingSettingsControls(GameObject panel, SettingsUI ui)
        {
            EnsureChildText(panel.transform, "SettingsTitle", "CAI DAT HE THONG", 22f, new Vector2(0f, 290f), new Vector2(360f, 36f));

            var masterSlider = EnsureSliderRow(panel.transform, "MasterRow", "Am luong Tong:", new Vector2(0f, 220f), 0f, 1f, 1f);
            var musicSlider = EnsureSliderRow(panel.transform, "MusicRow", "Nhac nen:", new Vector2(0f, 165f), 0f, 1f, 0.8f);
            var sfxSlider = EnsureSliderRow(panel.transform, "SfxRow", "Hieu ung (SFX):", new Vector2(0f, 110f), 0f, 1f, 1f);
            var speedSlider = EnsureSliderRow(panel.transform, "SpeedRow", "Toc do chay:", new Vector2(0f, 55f), 0.7f, 1.5f, 1f);

            var autoSaveToggle = EnsureToggleRow(panel.transform, "AutoSaveToggle", "Tu dong luu game moi ngay", new Vector2(-20f, -5f), true);
            var showFpsToggle = EnsureToggleRow(panel.transform, "ShowFpsToggle", "Hien thi FPS", new Vector2(-20f, -50f), false);

            var saveBtn = EnsureChildButton(panel.transform, "SaveBtn", "Luu Game", new Vector2(-100f, -120f), new Vector2(160f, 40f), new Color(0.22f, 0.56f, 0.26f, 1f));
            var loadBtn = EnsureChildButton(panel.transform, "LoadBtn", "Tai Lai", new Vector2(100f, -120f), new Vector2(160f, 40f), new Color(0.24f, 0.45f, 0.65f, 1f));
            var logoutBtn = EnsureChildButton(panel.transform, "LogoutBtn", "Dang xuat", new Vector2(-100f, -175f), new Vector2(160f, 40f), new Color(0.72f, 0.42f, 0.16f, 1f));
            var quitBtn = EnsureChildButton(panel.transform, "QuitBtn", "Thoat", new Vector2(100f, -175f), new Vector2(160f, 40f), new Color(0.55f, 0.22f, 0.22f, 1f));

            var closeBtn = FindChildComponent<Button>(panel, "XBtn")
                        ?? EnsureChildButton(panel.transform, "XBtn", "Dong", new Vector2(0f, -245f), new Vector2(160f, 40f), new Color(0.65f, 0.25f, 0.25f, 1f));
            SetRectPosition(closeBtn.gameObject, new Vector2(0f, -245f), new Vector2(160f, 40f));
            SetRectPosition(saveBtn.gameObject, new Vector2(-100f, -120f), new Vector2(160f, 40f));
            SetRectPosition(logoutBtn.gameObject, new Vector2(-100f, -175f), new Vector2(160f, 40f));
            SetRectPosition(quitBtn.gameObject, new Vector2(100f, -175f), new Vector2(160f, 40f));

            var lastSavedTxt = EnsureChildText(panel.transform, "LastSavedText", "Chua luu", 13f, new Vector2(0f, -290f), new Vector2(360f, 24f));
            var versionTxt = EnsureChildText(panel.transform, "VersionText", "FarmLife V6.1", 12f, new Vector2(0f, -315f), new Vector2(360f, 22f));

            var so = new SerializedObject(ui);
            SetRef(so, "masterSlider", masterSlider);
            SetRef(so, "musicSlider", musicSlider);
            SetRef(so, "sfxSlider", sfxSlider);
            SetRef(so, "speedSlider", speedSlider);
            SetRef(so, "autoSaveToggle", autoSaveToggle);
            SetRef(so, "showFpsToggle", showFpsToggle);
            SetRef(so, "saveButton", saveBtn);
            SetRef(so, "loadButton", loadBtn);
            SetRef(so, "logoutButton", logoutBtn);
            SetRef(so, "quitButton", quitBtn);
            SetRef(so, "closeButton", closeBtn);
            SetRef(so, "lastSavedText", lastSavedTxt);
            SetRef(so, "versionText", versionTxt);
            so.ApplyModifiedProperties();
        }

        private static void WireQuestAndChatDrawers()
        {
            var questBar = FindInactive("QuestBar");
            if (questBar != null)
            {
                questBar.SetActive(true);
                var drawer = ConfigureSideDrawer(questBar, DrawerEdge.Left, false);
                var listParent = EnsureQuestListLayout(questBar, out var claimBtn);

                var questUI = questBar.GetComponent<QuestUI>() ?? questBar.AddComponent<QuestUI>();
                var so = new SerializedObject(questUI);
                SetRef(so, "questBarRoot", questBar);
                SetRef(so, "sideDrawer", drawer);
                SetRef(so, "summaryQuestText", FindChildComponent<TMP_Text>(questBar, "QuestText"));
                SetRef(so, "questListParent", listParent);
                SetRef(so, "claimFirstCompletedButton", claimBtn);
                so.ApplyModifiedProperties();
            }

            var chatBar = FindInactive("ChatBar");
            if (chatBar != null)
            {
                chatBar.SetActive(true);
                var drawer = ConfigureSideDrawer(chatBar, DrawerEdge.Right, false);
                WireChatBarWidgets(chatBar, drawer);
            }
        }

        private static void WireNotificationBanner()
        {
            var notif = FindInactive("Notification");
            if (notif == null) return;
            var banner = notif.GetComponent<NotificationBanner>() ?? notif.AddComponent<NotificationBanner>();
            var titleT = EnsureChildText(notif.transform, "NotifTitle", "Thong bao", 18f, new Vector2(0f, 14f), new Vector2(360f, 26f));
            var msgT = EnsureChildText(notif.transform, "NotifMessage", "", 15f, new Vector2(0f, -12f), new Vector2(360f, 34f));
            var so = new SerializedObject(banner);
            SetRef(so, "bannerPanel", notif);
            SetRef(so, "titleText", titleT);
            SetRef(so, "messageText", msgT);
            so.ApplyModifiedProperties();
            notif.SetActive(false);
        }

        private static void WireDragAndDrop(GameObject gmGo)
        {
            var dragIcon = FindInactive("DragIcon");
            ItemDragHandler overlayHandler = null;
            if (dragIcon != null)
            {
                var img = dragIcon.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
                overlayHandler = dragIcon.GetComponent<ItemDragHandler>() ?? dragIcon.AddComponent<ItemDragHandler>();
                var dSo = new SerializedObject(overlayHandler);
                SetBool(dSo, "isOverlayObject", true);
                dSo.ApplyModifiedProperties();
                dragIcon.SetActive(false);
            }

            var dropMgr = FindInactive("DropDragManager");
            var invMgr = FindInactive("InventoryManager");
            var invCtrl = invMgr != null ? invMgr.GetComponent<InventoryController>() : gmGo.GetComponent<InventoryController>();
            if (dropMgr != null)
            {
                var coord = dropMgr.GetComponent<DragDropCoordinator>() ?? dropMgr.AddComponent<DragDropCoordinator>();
                var cSo = new SerializedObject(coord);
                SetRef(cSo, "dragOverlay", overlayHandler);
                SetRef(cSo, "inventoryController", invCtrl);
                cSo.ApplyModifiedProperties();
            }
        }

        private static SideDrawerPanel ConfigureSideDrawer(GameObject panelGo, DrawerEdge edge, bool startOpen)
        {
            var drawer = panelGo.GetComponent<SideDrawerPanel>() ?? panelGo.AddComponent<SideDrawerPanel>();
            var rect = panelGo.GetComponent<RectTransform>();
            drawer.Configure(edge, rect, null, null, startOpen);

            var tab = rect != null ? rect.Find("DrawerToggleTab") : null;
            var btn = tab != null ? tab.GetComponent<Button>() : null;
            var arrow = tab != null ? tab.GetComponentInChildren<TMP_Text>(true) : null;

            var dSo = new SerializedObject(drawer);
            SetEnum(dSo, "edge", (int)edge);
            SetRef(dSo, "drawerRect", rect);
            SetRef(dSo, "toggleButton", btn);
            SetRef(dSo, "arrowLabel", arrow);
            SetBool(dSo, "startOpen", startOpen);
            dSo.ApplyModifiedProperties();
            return drawer;
        }

        private static Transform EnsureQuestListLayout(GameObject questBar, out Button claimBtn)
        {
            var listTf = questBar.transform.Find("QuestList");
            if (listTf == null)
            {
                var listGo = new GameObject("QuestList", typeof(RectTransform), typeof(VerticalLayoutGroup));
                listGo.transform.SetParent(questBar.transform, false);
                var rt = listGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(12f, 52f);
                rt.offsetMax = new Vector2(-12f, -48f);
                var vlg = listGo.GetComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.childControlHeight = false;
                vlg.childControlWidth = true;
                listTf = listGo.transform;
            }

            claimBtn = EnsureChildButton(questBar.transform, "ClaimQuestBtn", "Nhan thuong",
                new Vector2(0f, -125f), new Vector2(160f, 34f), new Color(0.22f, 0.56f, 0.25f, 1f));
            var btnRt = claimBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 10f);
            return listTf;
        }

        private static void WireChatBarWidgets(GameObject chatBar, SideDrawerPanel drawer)
        {
            var textBar = FindChild(chatBar, "TextBar");
            Transform msgContent = null;
            if (textBar != null)
            {
                var existing = textBar.transform.Find("MessagesContent");
                if (existing == null)
                {
                    var mcGo = new GameObject("MessagesContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
                    mcGo.transform.SetParent(textBar.transform, false);
                    var rt = mcGo.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = new Vector2(8f, 44f);
                    rt.offsetMax = new Vector2(-8f, -8f);
                    var vlg = mcGo.GetComponent<VerticalLayoutGroup>();
                    vlg.spacing = 6f;
                    vlg.childControlHeight = false;
                    vlg.childControlWidth = true;
                    existing = mcGo.transform;
                }
                msgContent = existing;
            }

            var textEnter = FindChild(chatBar, "TextEnter");
            TMP_InputField chatInput = null;
            if (textEnter != null)
            {
                chatInput = EnsureInputField(textEnter, "ChatQueryInput", "Hoi tro ly AI...", false);
            }

            var sendBtn = EnsureChildButton(chatBar.transform, "SendBtn", "Gui",
                new Vector2(95f, -135f), new Vector2(64f, 32f), new Color(0.18f, 0.48f, 0.72f, 1f));
            var sendRt = sendBtn.GetComponent<RectTransform>();
            sendRt.anchorMin = new Vector2(1f, 0f);
            sendRt.anchorMax = new Vector2(1f, 0f);
            sendRt.pivot = new Vector2(1f, 0f);
            sendRt.anchoredPosition = new Vector2(-10f, 10f);

            var chatUI = chatBar.GetComponent<AIChatUI>() ?? chatBar.AddComponent<AIChatUI>();
            var so = new SerializedObject(chatUI);
            SetRef(so, "windowRoot", chatBar);
            SetRef(so, "sideDrawer", drawer);
            SetRef(so, "messageContainer", msgContent);
            SetRef(so, "queryInputField", chatInput);
            SetRef(so, "sendButton", sendBtn);
            so.ApplyModifiedProperties();
        }

        // ==================== PREFAB BUILDERS (SLOTS & WINDMILL ROW) ====================

        [MenuItem("FarmLife/4. Rebuild Slot & Windmill Prefabs")]
        public static void EnsurePrefabsFixedAndCreated()
        {
            EnsureFolder("Assets/Prefab");
            FixSlotPrefab("Assets/Prefab/Slot_UI.prefab");
            BuildDedicatedContainerSlotPrefab();
            BuildWindmillRecipeRowPrefab();
        }

        private static void FixSlotPrefab(string prefabPath)
        {
            if (!System.IO.File.Exists(prefabPath)) return;
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                WireSlotHierarchyClean(root);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireSlotHierarchyClean(GameObject root)
        {
            if (root == null) return;
            var slotComp = root.GetComponent<InventorySlotUI>() ?? root.AddComponent<InventorySlotUI>();
            if (root.GetComponent<ItemDragHandler>() == null) root.AddComponent<ItemDragHandler>();
            if (root.GetComponent<ItemDropHandler>() == null) root.AddComponent<ItemDropHandler>();

            var iconGo = FindChild(root, "Icon") ?? FindChild(root, "Item_Icon");
            var hlGo = FindChild(root, "Highlight") ?? FindChild(root, "HighLight");
            var txtGo = FindChild(root, "Text (TMP)");

            Image iconImg = iconGo != null ? iconGo.GetComponent<Image>() : null;
            Image hlImg = hlGo != null ? hlGo.GetComponent<Image>() : null;
            TMP_Text tmp = txtGo != null ? txtGo.GetComponent<TMP_Text>() : root.GetComponentInChildren<TMP_Text>(true);

            if (iconImg != null)
            {
                iconImg.sprite = null;
                iconImg.enabled = false;
                iconImg.raycastTarget = false;
                iconGo.SetActive(false);
            }
            if (hlImg != null)
            {
                hlImg.enabled = false;
                hlImg.raycastTarget = false;
                hlGo.SetActive(false);
            }
            if (tmp != null)
            {
                tmp.text = string.Empty;
                tmp.raycastTarget = false;
            }

            var so = new SerializedObject(slotComp);
            SetRef(so, "iconImage", iconImg);
            SetRef(so, "amountText", tmp);
            SetRef(so, "highlightBorder", hlImg);
            so.ApplyModifiedProperties();
        }

        private static void BuildDedicatedContainerSlotPrefab()
        {
            const string targetPath = "Assets/Prefab/Container_Slot_UI.prefab";
            const string visualSourcePath = "Assets/Prefab/Chest_Slot_UI.prefab";

            GameObject go;
            if (System.IO.File.Exists(visualSourcePath))
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(visualSourcePath);
                go = Object.Instantiate(src);
                go.name = "Container_Slot_UI";
            }
            else
            {
                go = new GameObject("Container_Slot_UI", typeof(RectTransform), typeof(Image));
                go.GetComponent<Image>().color = new Color(0.32f, 0.24f, 0.17f, 0.96f);

                var hl = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
                hl.transform.SetParent(go.transform, false);
                var hrt = hl.GetComponent<RectTransform>();
                hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.sizeDelta = Vector2.zero;

                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(go.transform, false);
                var irt = icon.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.14f, 0.14f); irt.anchorMax = new Vector2(0.86f, 0.86f);
                irt.sizeDelta = Vector2.zero;

                var qty = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
                qty.transform.SetParent(go.transform, false);
                var qrt = qty.GetComponent<RectTransform>();
                qrt.anchorMin = Vector2.zero; qrt.anchorMax = Vector2.one;
                qrt.offsetMin = new Vector2(3f, 2f); qrt.offsetMax = new Vector2(-4f, -2f);
            }

            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(66f, 66f);
            }

            WireSlotHierarchyClean(go);
            PrefabUtility.SaveAsPrefabAsset(go, targetPath);
            Object.DestroyImmediate(go);
        }

        private static void BuildWindmillRecipeRowPrefab()
        {
            const string path = "Assets/Prefab/Windmill_Recipe_Row.prefab";
            var row = new GameObject("Windmill_Recipe_Row", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(WindmillRecipeRowUI));
            var rrt = row.GetComponent<RectTransform>();
            rrt.sizeDelta = new Vector2(540f, 60f);
            row.GetComponent<Image>().color = new Color(0.24f, 0.19f, 0.14f, 0.94f);
            var le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 60f;
            le.minHeight = 58f;

            var selectBtn = row.GetComponent<Button>();

            // Product icon on the left
            var iconFrame = new GameObject("ProductIconFrame", typeof(RectTransform), typeof(Image));
            iconFrame.transform.SetParent(row.transform, false);
            var fRt = iconFrame.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0.5f); fRt.anchorMax = new Vector2(0f, 0.5f);
            fRt.pivot = new Vector2(0f, 0.5f);
            fRt.anchoredPosition = new Vector2(8f, 0f);
            fRt.sizeDelta = new Vector2(46f, 46f);
            iconFrame.GetComponent<Image>().color = new Color(0.16f, 0.13f, 0.10f, 0.90f);

            var iconGo = new GameObject("ProductIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(iconFrame.transform, false);
            var iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0.1f, 0.1f); iRt.anchorMax = new Vector2(0.9f, 0.9f);
            iRt.offsetMin = Vector2.zero; iRt.offsetMax = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Middle: product name + ingredients + duration
            var infoGo = new GameObject("RecipeInfoText", typeof(RectTransform), typeof(TextMeshProUGUI));
            infoGo.transform.SetParent(row.transform, false);
            var infoRt = infoGo.GetComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0f, 0.08f); infoRt.anchorMax = new Vector2(1f, 0.92f);
            infoRt.offsetMin = new Vector2(62f, 2f); infoRt.offsetMax = new Vector2(-196f, -2f);
            var infoTxt = infoGo.GetComponent<TextMeshProUGUI>();
            infoTxt.text = "San pham | Nguyen lieu | 60s";
            infoTxt.fontSize = 13f;
            infoTxt.color = new Color(0.97f, 0.94f, 0.86f, 1f);
            infoTxt.alignment = TextAlignmentOptions.MidlineLeft;
            infoTxt.raycastTarget = false;

            // Quantity controls: [-] [1] [+] and [Start]
            var minusBtn = EnsureChildButton(row.transform, "MinusBtn", "-", new Vector2(0f, 0f), new Vector2(30f, 32f), new Color(0.38f, 0.30f, 0.24f, 1f));
            AnchorRightCenter(minusBtn.gameObject, new Vector2(-162f, 0f), new Vector2(30f, 32f));

            var qtyTxt = EnsureChildText(row.transform, "QtyText", "1", 15f, Vector2.zero, new Vector2(32f, 30f));
            AnchorRightCenter(qtyTxt.gameObject, new Vector2(-128f, 0f), new Vector2(32f, 30f));
            qtyTxt.fontStyle = FontStyles.Bold;

            var plusBtn = EnsureChildButton(row.transform, "PlusBtn", "+", new Vector2(0f, 0f), new Vector2(30f, 32f), new Color(0.38f, 0.30f, 0.24f, 1f));
            AnchorRightCenter(plusBtn.gameObject, new Vector2(-94f, 0f), new Vector2(30f, 32f));

            var startBtn = EnsureChildButton(row.transform, "StartBtn", "Bat dau", new Vector2(0f, 0f), new Vector2(76f, 36f), new Color(0.24f, 0.56f, 0.26f, 1f));
            AnchorRightCenter(startBtn.gameObject, new Vector2(-10f, 0f), new Vector2(76f, 36f));
            var startTmp = startBtn.GetComponentInChildren<TMP_Text>();
            if (startTmp != null) startTmp.fontSize = 13f;

            var rowComp = row.GetComponent<WindmillRecipeRowUI>();
            var so = new SerializedObject(rowComp);
            SetRef(so, "selectRowButton", selectBtn);
            SetRef(so, "productIconImage", iconImg);
            SetRef(so, "recipeInfoText", infoTxt);
            SetRef(so, "minusButton", minusBtn);
            SetRef(so, "quantityText", qtyTxt);
            SetRef(so, "plusButton", plusBtn);
            SetRef(so, "startButton", startBtn);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(row, path);
            Object.DestroyImmediate(row);
        }

        private static void AnchorRightCenter(GameObject go, Vector2 anchoredPosFromRight, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = anchoredPosFromRight;
            rt.sizeDelta = size;
        }

        private static void WireHotbar()
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            GameObject hotbarGo = canvas.transform.Find("Hotbar_UI")?.gameObject ?? canvas.transform.Find("SlotContainer")?.gameObject;
            if (hotbarGo == null)
            {
                foreach (Transform child in canvas.transform)
                {
                    if (child.name == "Chest_UI" || child.name == "Silo" || child.name == "Storage") continue;
                    if (child.GetComponentsInChildren<InventorySlotUI>(true).Length >= 4)
                    {
                        hotbarGo = child.gameObject;
                        break;
                    }
                }
            }

            if (hotbarGo == null)
            {
                var hbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Hotbar_UI.prefab");
                if (hbPrefab != null)
                {
                    hotbarGo = (GameObject)PrefabUtility.InstantiatePrefab(hbPrefab, canvas.transform);
                    hotbarGo.name = "Hotbar_UI";
                }
            }

            if (hotbarGo == null) return;
            hotbarGo.SetActive(true);
            var hotbar = hotbarGo.GetComponent<HotbarUI>() ?? hotbarGo.AddComponent<HotbarUI>();
            var slots = new List<InventorySlotUI>();
            foreach (var s in hotbarGo.GetComponentsInChildren<InventorySlotUI>(true))
            {
                if (s.gameObject != hotbarGo) slots.Add(s);
            }
            if (slots.Count == 0 && hotbarGo.GetComponent<InventorySlotUI>() != null)
            {
                slots.Add(hotbarGo.GetComponent<InventorySlotUI>());
            }

            // Sort horizontally left-to-right so keys 1..9 & 0 match visual slots!
            slots.Sort((a, b) =>
            {
                var rta = a.GetComponent<RectTransform>();
                var rtb = b.GetComponent<RectTransform>();
                float xa = rta != null ? rta.anchoredPosition.x : 0f;
                float xb = rtb != null ? rtb.anchoredPosition.x : 0f;
                return xa.CompareTo(xb);
            });

            var so = new SerializedObject(hotbar);
            var listProp = so.FindProperty("slotViews");
            listProp.ClearArray();
            for (int i = 0; i < slots.Count; i++)
            {
                bool enableSlot = i < GameConstants.DEFAULT_HOTBAR_SIZE;
                slots[i].gameObject.SetActive(enableSlot);
                if (enableSlot)
                {
                    WireSlotHierarchyClean(slots[i].gameObject);
                    int targetIdx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(targetIdx);
                    listProp.GetArrayElementAtIndex(targetIdx).objectReferenceValue = slots[i];
                }
            }
            so.ApplyModifiedProperties();
        }

        private static void WireInventoryPanel()
        {
            // Requirement #8: Player carries ONLY the 10-slot Hotbar; 24-slot portable InventoryPanel is deferred.
            var invMgr = FindInactive("InventoryManager") ?? GameObject.Find("InventoryManager");
            if (invMgr != null && invMgr.GetComponent<InventoryController>() == null)
            {
                invMgr.AddComponent<InventoryController>();
            }

            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;
            var legacyPanel = FindChild(canvas, "InventoryPanel");
            if (legacyPanel != null)
            {
                legacyPanel.SetActive(false);
            }
        }

        private static void WireChestAndContainers()
        {
            var chestMgr = FindInactive("ChestUIManager");
            if (chestMgr == null) return;
            var containerUI = chestMgr.GetComponent<ContainerUI>() ?? chestMgr.AddComponent<ContainerUI>();

            var slotPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Container_Slot_UI.prefab")
                               ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Chest_Slot_UI.prefab");

            var chestWin = FindInactive("Chest_UI") ?? FindInactive("Button_?_");
            Transform chestSlotsParent = null;
            Image seasonImg = null;
            ItemInfoPanelUI infoPanel = null;
            Button chestCloseBtn = null;
            Button takeAllBtn = null;
            TMP_Text sharedTitleTxt = null;
            TMP_Text sharedRuleTxt = null;

            if (chestWin != null)
            {
                // Disable tiny 60x60 Out_Bg so it never traps or hides slots
                var outBg = FindChild(chestWin, "Out_Bg");
                if (outBg != null) outBg.SetActive(false);
                var smallCornerImg = FindChild(chestWin, "Image");
                if (smallCornerImg != null && smallCornerImg.transform.parent != null && smallCornerImg.transform.parent.name == "Chest_Bg")
                {
                    smallCornerImg.SetActive(false);
                }

                chestSlotsParent = EnsureRectContainerSlotsGrid(
                    chestWin.transform,
                    "SlotContainer",
                    new Vector2(0.36f, 0.16f),
                    new Vector2(0.95f, 0.84f),
                    new Vector2(66f, 66f),
                    new Vector2(8f, 8f));

                // Left season visual illustration on Chest_UI
                var seasonTf = chestWin.transform.Find("SeasonIllustration");
                GameObject seasonGo;
                if (seasonTf == null)
                {
                    seasonGo = new GameObject("SeasonIllustration", typeof(RectTransform), typeof(Image));
                    seasonGo.transform.SetParent(chestWin.transform, false);
                }
                else seasonGo = seasonTf.gameObject;
                var srt = seasonGo.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0.05f, 0.44f);
                srt.anchorMax = new Vector2(0.33f, 0.84f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
                seasonImg = seasonGo.GetComponent<Image>();
                seasonImg.preserveAspect = true;
                seasonImg.color = Color.white;

                var infoGo = FindChild(chestWin, "ItemInfoPanel");
                infoPanel = infoGo != null ? infoGo.GetComponent<ItemInfoPanelUI>() : null;
                if (infoPanel == null)
                {
                    var panelObj = new GameObject("ItemInfoPanel", typeof(RectTransform), typeof(ItemInfoPanelUI));
                    panelObj.transform.SetParent(chestWin.transform, false);
                    infoPanel = panelObj.GetComponent<ItemInfoPanelUI>();
                }
                var irt = infoPanel.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.05f, 0.16f);
                irt.anchorMax = new Vector2(0.33f, 0.42f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;
                var nameTxt = EnsureChildText(infoPanel.transform, "InfoName", "", 15f, new Vector2(0f, 36f), new Vector2(240f, 26f));
                var descTxt = EnsureChildText(infoPanel.transform, "InfoDesc", "", 12f, new Vector2(0f, -10f), new Vector2(240f, 64f));
                var infoSo = new SerializedObject(infoPanel);
                SetRef(infoSo, "itemNameText", nameTxt);
                SetRef(infoSo, "descriptionText", descTxt);
                infoSo.ApplyModifiedProperties();

                sharedTitleTxt = EnsureChildText(chestWin.transform, "ChestTitle", "Ruong Do (Chest)", 20f, new Vector2(0f, 260f), new Vector2(360f, 32f));
                SetRectPosition(sharedTitleTxt.gameObject, new Vector2(0f, 260f), new Vector2(360f, 32f));
                sharedRuleTxt = EnsureChildText(chestWin.transform, "ChestRule", "", 12f, new Vector2(0f, 232f), new Vector2(560f, 24f));
                SetRectPosition(sharedRuleTxt.gameObject, new Vector2(0f, 232f), new Vector2(560f, 24f));
                chestCloseBtn = FindChildComponent<Button>(chestWin, "XBtn")
                             ?? EnsureChildButton(chestWin.transform, "XBtn", "X", new Vector2(492f, 252f), new Vector2(48f, 48f), new Color(0.75f, 0.22f, 0.22f, 1f));
                var chestDepositBtn = EnsureChildButton(chestWin.transform, "DepositAllBtn", "Cat do",
                    new Vector2(-95f, -252f), new Vector2(150f, 38f), new Color(0.24f, 0.45f, 0.68f, 1f));
                SetRectPosition(chestDepositBtn.gameObject, new Vector2(-95f, -252f), new Vector2(150f, 38f));
                takeAllBtn = EnsureChildButton(chestWin.transform, "TakeAllBtn", "Lay tat ca",
                    new Vector2(95f, -252f), new Vector2(150f, 38f), new Color(0.25f, 0.52f, 0.28f, 1f));
                SetRectPosition(takeAllBtn.gameObject, new Vector2(95f, -252f), new Vector2(150f, 38f));

                WireDirectContainerPanelView(chestWin, ContainerType.Chest, sharedTitleTxt, sharedRuleTxt, chestDepositBtn, takeAllBtn, chestCloseBtn);
                chestWin.SetActive(false);
            }

            // Silo Window + Dedicated SlotContainer (fits 32 slots inside 896x521 cleanly)
            var siloWin = FindInactive("Silo");
            Transform siloSlotsParent = null;
            Button siloCloseBtn = null;
            if (siloWin != null)
            {
                var oldSiloGrid = siloWin.transform.Find("SiloSlotsGrid");
                if (oldSiloGrid != null) Object.DestroyImmediate(oldSiloGrid.gameObject);

                siloSlotsParent = EnsureRectContainerSlotsGrid(
                    siloWin.transform,
                    "SlotContainer",
                    new Vector2(0.06f, 0.16f),
                    new Vector2(0.94f, 0.69f),
                    new Vector2(58f, 58f),
                    new Vector2(6f, 6f));
                var siloTitle = EnsureChildText(siloWin.transform, "SiloTitle", "Kho Luong Thuc (Silo)", 22f, new Vector2(0f, 220f), new Vector2(380f, 34f));
                var siloRule = EnsureChildText(siloWin.transform, "SiloRule", "Chi chua nong san (chong hong theo thoi gian).", 14f, new Vector2(0f, 188f), new Vector2(560f, 24f));
                var siloDeposit = EnsureChildButton(siloWin.transform, "DepositCropsBtn", "Cat tat ca Nong san",
                    new Vector2(-115f, -210f), new Vector2(200f, 38f), new Color(0.24f, 0.45f, 0.68f, 1f));
                var siloTake = EnsureChildButton(siloWin.transform, "TakeAllBtn", "Lay tat ca",
                    new Vector2(115f, -210f), new Vector2(180f, 38f), new Color(0.25f, 0.52f, 0.28f, 1f));
                siloCloseBtn = FindChildComponent<Button>(siloWin, "XBtn")
                            ?? EnsureChildButton(siloWin.transform, "XBtn", "X", new Vector2(401f, 217f), new Vector2(60f, 60f), new Color(0.75f, 0.22f, 0.22f, 1f));

                WireDirectContainerPanelView(siloWin, ContainerType.Silo, siloTitle, siloRule, siloDeposit, siloTake, siloCloseBtn);
                siloWin.SetActive(false);
            }

            // Storage Window + Dedicated SlotContainer + Filter Tabs (fits 24 slots below tabs cleanly)
            var storageWin = FindInactive("Storage");
            Transform storageSlotsParent = null;
            Button storageCloseBtn = null;
            GameObject filterTabsBar = null;
            Button tabAll = null, tabTool = null, tabSeed = null, tabFish = null, tabAnimal = null;
            if (storageWin != null)
            {
                var oldStorageGrid = storageWin.transform.Find("StorageSlotsGrid");
                if (oldStorageGrid != null) Object.DestroyImmediate(oldStorageGrid.gameObject);

                storageSlotsParent = EnsureRectContainerSlotsGrid(
                    storageWin.transform,
                    "SlotContainer",
                    new Vector2(0.06f, 0.16f),
                    new Vector2(0.94f, 0.63f),
                    new Vector2(58f, 58f),
                    new Vector2(6f, 6f));
                var stTitle = EnsureChildText(storageWin.transform, "StorageTitle", "Nha Kho (Storage)", 22f, new Vector2(0f, 222f), new Vector2(360f, 32f));
                var stRule = EnsureChildText(storageWin.transform, "StorageRule", "Chua dung cu, hat giong, ca, vat nuoi.", 13f, new Vector2(0f, 195f), new Vector2(480f, 22f));

                filterTabsBar = EnsureHorizontalTabBar(storageWin.transform, "FilterTabs", new Vector2(0f, 162f), new Vector2(660f, 34f));
                tabAll = EnsureChildButton(filterTabsBar.transform, "TabAll", "Tat ca", Vector2.zero, new Vector2(105f, 30f), new Color(0.32f, 0.35f, 0.42f, 1f));
                tabTool = EnsureChildButton(filterTabsBar.transform, "TabTool", "Dung cu", Vector2.zero, new Vector2(105f, 30f), new Color(0.32f, 0.35f, 0.42f, 1f));
                tabSeed = EnsureChildButton(filterTabsBar.transform, "TabSeed", "Hat giong", Vector2.zero, new Vector2(105f, 30f), new Color(0.32f, 0.35f, 0.42f, 1f));
                tabFish = EnsureChildButton(filterTabsBar.transform, "TabFish", "Ca", Vector2.zero, new Vector2(95f, 30f), new Color(0.32f, 0.35f, 0.42f, 1f));
                tabAnimal = EnsureChildButton(filterTabsBar.transform, "TabAnimal", "Vat nuoi", Vector2.zero, new Vector2(115f, 30f), new Color(0.32f, 0.35f, 0.42f, 1f));

                var stDeposit = EnsureChildButton(storageWin.transform, "DepositAllBtn", "Cat do phu hop",
                    new Vector2(-115f, -210f), new Vector2(190f, 38f), new Color(0.24f, 0.45f, 0.68f, 1f));
                var stTake = EnsureChildButton(storageWin.transform, "TakeAllBtn", "Lay tat ca",
                    new Vector2(115f, -210f), new Vector2(180f, 38f), new Color(0.25f, 0.52f, 0.28f, 1f));
                storageCloseBtn = FindChildComponent<Button>(storageWin, "XBtn")
                               ?? EnsureChildButton(storageWin.transform, "XBtn", "X", new Vector2(401f, 217f), new Vector2(60f, 60f), new Color(0.75f, 0.22f, 0.22f, 1f));

                WireDirectContainerPanelView(storageWin, ContainerType.Storage, stTitle, stRule, stDeposit, stTake, storageCloseBtn);
                storageWin.SetActive(false);
            }

            var plants = LoadSprites(SpritePackRoot + "Objects/Basic_Plants.png");
            Sprite PickPlant(int idx) => plants != null && plants.Length > 0 ? plants[Mathf.Clamp(idx, 0, plants.Length - 1)] : null;

            var so = new SerializedObject(containerUI);
            SetRef(so, "windowRoot", chestWin);
            SetRef(so, "titleText", sharedTitleTxt);
            SetRef(so, "subtitleRuleText", sharedRuleTxt);
            SetRef(so, "seasonIllustrationImage", seasonImg);
            SetRef(so, "springSprite", PickPlant(5));
            SetRef(so, "summerSprite", PickPlant(10));
            SetRef(so, "autumnSprite", PickPlant(3));
            SetRef(so, "winterSprite", PickPlant(11));
            SetRef(so, "slotsParent", chestSlotsParent);
            SetRef(so, "siloWindowRoot", siloWin);
            SetRef(so, "siloSlotsParent", siloSlotsParent);
            SetRef(so, "siloCloseButton", siloCloseBtn);
            SetRef(so, "storageWindowRoot", storageWin);
            SetRef(so, "storageSlotsParent", storageSlotsParent);
            SetRef(so, "storageCloseButton", storageCloseBtn);
            SetRef(so, "filterTabsBar", filterTabsBar);
            SetRef(so, "tabAllButton", tabAll);
            SetRef(so, "tabToolButton", tabTool);
            SetRef(so, "tabSeedButton", tabSeed);
            SetRef(so, "tabFishButton", tabFish);
            SetRef(so, "tabAnimalButton", tabAnimal);
            if (slotPrefabAsset != null) SetRef(so, "slotPrefab", slotPrefabAsset);
            SetRef(so, "infoPanel", infoPanel);
            SetRef(so, "closeButton", chestCloseBtn);
            SetRef(so, "takeAllButton", takeAllBtn);
            so.ApplyModifiedProperties();
        }

        private static Transform EnsureRectContainerSlotsGrid(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 cellSize, Vector2 spacing)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(GridLayoutGroup));
            if (existing == null) go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            EnsureGridLayout(go, cellSize, spacing);
            return go.transform;
        }

        private static void WireDirectContainerPanelView(GameObject panelGo, ContainerType type, TMP_Text titleTxt,
            TMP_Text ruleTxt, Button depositBtn, Button takeBtn, Button closeBtn)
        {
            var view = panelGo.GetComponent<ContainerPanelView>() ?? panelGo.AddComponent<ContainerPanelView>();
            var vSo = new SerializedObject(view);
            SetEnum(vSo, "containerType", (int)type);
            SetRef(vSo, "titleText", titleTxt);
            SetRef(vSo, "ruleText", ruleTxt);
            SetRef(vSo, "depositMatchingButton", depositBtn);
            SetRef(vSo, "takeAllButton", takeBtn);
            SetRef(vSo, "closeButton", closeBtn);
            vSo.ApplyModifiedProperties();
        }

        private static void WireWindmill()
        {
            var windmillPanel = FindInactive("Windmills");
            if (windmillPanel != null)
            {
                var prodUI = windmillPanel.GetComponent<ProductionUI>() ?? windmillPanel.AddComponent<ProductionUI>();
                var inputItem = FindChild(windmillPanel, "InputItem");
                var outputItem = FindChild(windmillPanel, "OutputItem");
                var arrowGo = FindChild(windmillPanel, "Arrow");

                Image inputPreviewImg = null;
                TMP_Text inputCornerTxt = null;
                if (inputItem != null)
                {
                    var oldHlg = inputItem.GetComponent<HorizontalLayoutGroup>();
                    if (oldHlg != null) Object.DestroyImmediate(oldHlg);
                    EnsurePreviewSlotOverlay(inputItem.transform, out inputPreviewImg, out inputCornerTxt);
                }

                Image outputPreviewImg = null;
                TMP_Text outputCornerTxt = null;
                if (outputItem != null)
                {
                    var oldHlg = outputItem.GetComponent<HorizontalLayoutGroup>();
                    if (oldHlg != null) Object.DestroyImmediate(oldHlg);
                    EnsurePreviewSlotOverlay(outputItem.transform, out outputPreviewImg, out outputCornerTxt);
                }

                Image arrowImg = arrowGo != null ? arrowGo.GetComponent<Image>() : null;
                var arrowTimerTxt = EnsureChildText(windmillPanel.transform, "ArrowTimerText", "San sang", 14f,
                    new Vector2(-202f, 0f), new Vector2(96f, 40f));
                SetRectPosition(arrowTimerTxt.gameObject, new Vector2(-202f, 0f), new Vector2(96f, 40f));
                arrowTimerTxt.fontStyle = FontStyles.Bold;

                var recipeTf = windmillPanel.transform.Find("RecipeList");
                GameObject recGo;
                if (recipeTf == null)
                {
                    recGo = new GameObject("RecipeList", typeof(RectTransform), typeof(VerticalLayoutGroup));
                    recGo.transform.SetParent(windmillPanel.transform, false);
                    recipeTf = recGo.transform;
                }
                else
                {
                    recGo = recipeTf.gameObject;
                }

                var rrt = recGo.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.32f, 0.24f);
                rrt.anchorMax = new Vector2(0.95f, 0.85f);
                rrt.offsetMin = Vector2.zero;
                rrt.offsetMax = Vector2.zero;
                var vlg = recGo.GetComponent<VerticalLayoutGroup>() ?? recGo.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.childControlHeight = false;
                vlg.childControlWidth = true;
                vlg.childForceExpandHeight = false;
                vlg.childForceExpandWidth = true;

                EnsureChildText(windmillPanel.transform, "WindmillTitle", "COI XAY GIO (WINDMILL)", 20f, new Vector2(60f, 224f), new Vector2(400f, 32f));
                var progressTxt = EnsureChildText(windmillPanel.transform, "ProgressText", "Chon cong thuc de xem nguyen lieu.", 14f,
                    new Vector2(115f, -155f), new Vector2(460f, 32f));
                SetRectPosition(progressTxt.gameObject, new Vector2(115f, -155f), new Vector2(460f, 32f));

                var xBtn = FindChildComponent<Button>(windmillPanel, "XBtn");
                var rowPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Windmill_Recipe_Row.prefab");

                var collectBtn = EnsureChildButton(windmillPanel.transform, "CollectBtn", "Thu hoach thanh pham",
                    new Vector2(115f, -205f), new Vector2(210f, 38f), new Color(0.22f, 0.55f, 0.25f, 1f));
                SetRectPosition(collectBtn.gameObject, new Vector2(115f, -205f), new Vector2(210f, 38f));

                var so = new SerializedObject(prodUI);
                SetRef(so, "windowRoot", windmillPanel);
                SetRef(so, "inputPreviewImage", inputPreviewImg);
                SetRef(so, "inputCornerQtyText", inputCornerTxt);
                SetRef(so, "outputPreviewImage", outputPreviewImg);
                SetRef(so, "outputCornerQtyText", outputCornerTxt);
                SetRef(so, "arrowImage", arrowImg);
                SetRef(so, "arrowTimerText", arrowTimerTxt);
                SetRef(so, "recipeListParent", recipeTf);
                if (rowPrefabAsset != null) SetRef(so, "recipeCardPrefab", rowPrefabAsset);
                if (inputItem != null) SetRef(so, "inputSlotsParent", inputItem.transform);
                if (outputItem != null) SetRef(so, "outputSlotsParent", outputItem.transform);
                SetRef(so, "progressText", progressTxt);
                SetRef(so, "closeButton", xBtn);
                SetRef(so, "collectAllButton", collectBtn);
                so.ApplyModifiedProperties();
                windmillPanel.SetActive(false);
            }

            var worldWindmill = FindInactive("windmills");
            if (worldWindmill != null)
            {
                if (worldWindmill.GetComponent<WindmillView>() == null) worldWindmill.AddComponent<WindmillView>();
                EnsureTriggerCollider2D(worldWindmill);
            }
        }

        private static void EnsurePreviewSlotOverlay(Transform slotRoot, out Image previewImg, out TMP_Text cornerTxt)
        {
            var pTf = slotRoot.Find("PreviewIcon");
            GameObject pGo;
            if (pTf == null)
            {
                pGo = new GameObject("PreviewIcon", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(slotRoot, false);
            }
            else pGo = pTf.gameObject;
            var prt = pGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.14f, 0.16f);
            prt.anchorMax = new Vector2(0.86f, 0.88f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            previewImg = pGo.GetComponent<Image>();
            previewImg.preserveAspect = true;
            previewImg.raycastTarget = false;
            previewImg.enabled = false;

            var qTf = slotRoot.Find("CornerQty");
            GameObject qGo;
            if (qTf == null)
            {
                qGo = new GameObject("CornerQty", typeof(RectTransform), typeof(TextMeshProUGUI));
                qGo.transform.SetParent(slotRoot, false);
            }
            else qGo = qTf.gameObject;
            var qrt = qGo.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.06f, 0.04f);
            qrt.anchorMax = new Vector2(0.94f, 0.36f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;
            cornerTxt = qGo.GetComponent<TMP_Text>();
            cornerTxt.fontSize = 15f;
            cornerTxt.fontStyle = FontStyles.Bold;
            cornerTxt.alignment = TextAlignmentOptions.BottomRight;
            cornerTxt.color = Color.white;
            cornerTxt.raycastTarget = false;
            cornerTxt.text = string.Empty;
        }

        private static void WireGreenhouse()
        {
            var panel = FindInactive("GeenHouser");
            if (panel != null)
            {
                var ghUI = panel.GetComponent<GreenhouseUI>() ?? panel.AddComponent<GreenhouseUI>();
                EnsureChildText(panel.transform, "GreenhouseTitle", "NHA KINH (GREENHOUSE)", 24f, new Vector2(0f, 440f), new Vector2(480f, 40f));
                var statusTxt = EnsureChildText(panel.transform, "StatusText", "Trong moi loai cay quanh nam! Bam vao Chau de gieo/tuoi/thu.", 16f,
                    new Vector2(0f, 385f), new Vector2(760f, 36f));

                var xBtn = FindChildComponent<Button>(panel, "XBtn")
                        ?? EnsureChildButton(panel.transform, "XBtn", "X", new Vector2(440f, 440f), new Vector2(56f, 56f), new Color(0.75f, 0.22f, 0.22f, 1f));
                var waterBtn = EnsureChildButton(panel.transform, "WaterAllBtn", "Tuoi tat ca",
                    new Vector2(-120f, -380f), new Vector2(180f, 44f), new Color(0.20f, 0.50f, 0.78f, 1f));
                var harvestBtn = EnsureChildButton(panel.transform, "HarvestAllBtn", "Thu hoach het",
                    new Vector2(120f, -380f), new Vector2(180f, 44f), new Color(0.24f, 0.58f, 0.28f, 1f));

                var potNames = new[] { "Pot", "Pot (1)", "Pot (2)", "Pot (3)" };
                var potButtons = new List<Button>();
                var potLabels = new List<TMP_Text>();
                for (int i = 0; i < potNames.Length; i++)
                {
                    var potGo = FindChild(panel, potNames[i]);
                    if (potGo == null)
                    {
                        potGo = new GameObject(potNames[i], typeof(RectTransform), typeof(Image), typeof(Button));
                        potGo.transform.SetParent(panel.transform, false);
                        var prt = potGo.GetComponent<RectTransform>();
                        prt.anchoredPosition = new Vector2(-297f + i * 195f, 22f);
                        prt.sizeDelta = new Vector2(140f, 140f);
                        potGo.GetComponent<Image>().color = new Color(0.38f, 0.26f, 0.16f, 0.92f);
                    }
                    else
                    {
                        var prt = potGo.GetComponent<RectTransform>();
                        if (prt != null && prt.sizeDelta.x < 100f)
                        {
                            prt.sizeDelta = new Vector2(120f, 120f);
                        }
                    }

                    var btn = EnsureButtonOnGraphic(potGo);
                    var lbl = EnsureChildText(potGo.transform, "PotStatus", $"Chau {i + 1}\n[Gieo]", 14f, Vector2.zero, new Vector2(115f, 90f));
                    potButtons.Add(btn);
                    potLabels.Add(lbl);
                }

                var so = new SerializedObject(ghUI);
                SetRef(so, "windowRoot", panel);
                SetRef(so, "statusText", statusTxt);
                SetRef(so, "closeButton", xBtn);
                SetRef(so, "waterAllButton", waterBtn);
                SetRef(so, "harvestAllButton", harvestBtn);
                WriteObjectList(so.FindProperty("potButtons"), potButtons);
                WriteObjectList(so.FindProperty("potLabels"), potLabels);
                so.ApplyModifiedProperties();
                panel.SetActive(false);
            }

            var worldGh = FindInactive("greenhouse");
            if (worldGh != null)
            {
                if (worldGh.GetComponent<GreenhouseInteractable>() == null) worldGh.AddComponent<GreenhouseInteractable>();
                EnsureTriggerCollider2D(worldGh);
            }
        }

        private static void WireSleepHouse()
        {
            var house = FindInactive("Player_House");
            if (house != null)
            {
                if (house.GetComponent<SleepInteractable>() == null) house.AddComponent<SleepInteractable>();
                EnsureTriggerCollider2D(house);
            }

            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            var sleepPanel = FindChild(canvas, "HouseSleepPanel");
            if (sleepPanel == null)
            {
                sleepPanel = new GameObject("HouseSleepPanel", typeof(RectTransform), typeof(Image), typeof(HouseSleepUI));
                sleepPanel.transform.SetParent(canvas.transform, false);
                var rt = sleepPanel.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(440f, 260f);
                sleepPanel.GetComponent<Image>().color = new Color(0.14f, 0.12f, 0.18f, 0.95f);
            }
            else if (sleepPanel.GetComponent<HouseSleepUI>() == null)
            {
                sleepPanel.AddComponent<HouseSleepUI>();
            }

            EnsureChildText(sleepPanel.transform, "Title", "NHA CHINH (PLAYER HOUSE)", 20f, new Vector2(0f, 96f), new Vector2(360f, 32f));
            var statusTxt = EnsureChildText(sleepPanel.transform, "StatusText", "Nghi ngoi +8 gio (Chi ngu khi Energy <= 30%)", 15f, new Vector2(0f, 22f), new Vector2(390f, 96f));
            statusTxt.text = "Nghi ngoi +8 gio (Chi ngu khi Energy <= 30%)";

            var sleepBtn = EnsureChildButton(sleepPanel.transform, "SleepBtn", "Ngu (+8 gio)", new Vector2(-95f, -72f), new Vector2(175f, 40f), new Color(0.22f, 0.45f, 0.72f, 1f));
            var sleepLbl = sleepBtn.GetComponentInChildren<TMP_Text>();
            if (sleepLbl != null) sleepLbl.text = "Ngu (+8 gio)";

            var saveBtn = EnsureChildButton(sleepPanel.transform, "SaveBtn", "Luu Game", new Vector2(95f, -72f), new Vector2(150f, 40f), new Color(0.24f, 0.56f, 0.28f, 1f));
            var closeBtn = EnsureChildButton(sleepPanel.transform, "XBtn", "X", new Vector2(192f, 102f), new Vector2(34f, 34f), new Color(0.72f, 0.22f, 0.22f, 1f));

            var ui = sleepPanel.GetComponent<HouseSleepUI>();
            var so = new SerializedObject(ui);
            SetRef(so, "windowRoot", sleepPanel);
            SetRef(so, "statusText", statusTxt);
            SetRef(so, "sleepButton", sleepBtn);
            SetRef(so, "saveNowButton", saveBtn);
            SetRef(so, "closeButton", closeBtn);
            so.ApplyModifiedProperties();
            sleepPanel.SetActive(false);
        }

        private static void WireNpcPanels()
        {
            // Requirement #3: NPC_Chat is strictly a clean greeting dialogue bar; clicking anywhere opens Merchant / Villager trade!
            var npcChat = FindInactive("NPC_Chat");
            if (npcChat != null)
            {
                DestroyChildIfExists(npcChat.transform, "ReplyInputBox");
                DestroyChildIfExists(npcChat.transform, "SendReplyBtn");
                DestroyChildIfExists(npcChat.transform, "OpenTradeBtn");
                DestroyChildIfExists(npcChat.transform, "RequestQuestBtn");

                var npcUI = npcChat.GetComponent<NPCDialogueUI>() ?? npcChat.AddComponent<NPCDialogueUI>();
                var nameTxt = FindChildComponent<TMP_Text>(npcChat, "Name")
                           ?? EnsureChildText(npcChat.transform, "Name", "NPC", 22f, new Vector2(0f, 118f), new Vector2(520f, 36f));
                var dlgTxt = FindChildComponent<TMP_Text>(npcChat, "DialogueText")
                          ?? EnsureChildText(npcChat.transform, "DialogueText", "Xin chao!", 18f, new Vector2(0f, -10f), new Vector2(1400f, 180f));
                dlgTxt.alignment = TextAlignmentOptions.Center;

                var clickOverlayTf = npcChat.transform.Find("ClickAnywhereOverlay");
                GameObject clickGo;
                if (clickOverlayTf == null)
                {
                    clickGo = new GameObject("ClickAnywhereOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
                    clickGo.transform.SetParent(npcChat.transform, false);
                    var crt = clickGo.GetComponent<RectTransform>();
                    crt.anchorMin = Vector2.zero;
                    crt.anchorMax = Vector2.one;
                    crt.offsetMin = Vector2.zero;
                    crt.offsetMax = Vector2.zero;
                    clickGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
                }
                else clickGo = clickOverlayTf.gameObject;
                var clickBtn = EnsureButtonOnGraphic(clickGo);
                clickGo.transform.SetAsFirstSibling();

                var closeBtn = FindChildComponent<Button>(npcChat, "XBtn")
                            ?? EnsureChildButton(npcChat.transform, "XBtn", "X", new Vector2(880f, 128f), new Vector2(44f, 44f), new Color(0.65f, 0.24f, 0.24f, 1f));
                closeBtn.transform.SetAsLastSibling();

                var so = new SerializedObject(npcUI);
                SetRef(so, "windowRoot", npcChat);
                SetRef(so, "npcNameText", nameTxt);
                SetRef(so, "dialogueText", dlgTxt);
                SetRef(so, "clickAnywhereButton", clickBtn);
                SetRef(so, "closeButton", closeBtn);
                so.ApplyModifiedProperties();
                npcChat.SetActive(false);
            }

            // Requirement #5: NPCMerchant has ShopBtn -> scrollable BuyList (BuyForm rows) and SellBtn -> scrollable SellList (SellForm rows)
            var merchant = FindInactive("NPCMerchant");
            if (merchant != null)
            {
                DestroyChildIfExists(merchant.transform, "OfferList");
                DestroyChildIfExists(merchant.transform, "PrevBuyBtn");
                DestroyChildIfExists(merchant.transform, "NextBuyBtn");

                var merchUI = merchant.GetComponent<MerchantUI>() ?? merchant.AddComponent<MerchantUI>();
                var shopBtn = FindChildComponent<Button>(merchant, "ShopBtn");
                var sellTabBtn = FindChildComponent<Button>(merchant, "SellBtn");
                var xBtn = FindChildComponent<Button>(merchant, "XBtn");

                var buyForm = FindChild(merchant, "BuyForm");
                if (buyForm != null)
                {
                    if (buyForm.transform.parent != merchant.transform) buyForm.transform.SetParent(merchant.transform, false);
                    CenterTemplateRect(buyForm, new Vector2(550f, 100f));
                    buyForm.SetActive(false);
                }

                var sellForm = FindChild(merchant, "SellForm");
                if (sellForm != null)
                {
                    if (sellForm.transform.parent != merchant.transform) sellForm.transform.SetParent(merchant.transform, false);
                    CenterTemplateRect(sellForm, new Vector2(550f, 100f));
                    sellForm.SetActive(false);
                }

                var buyListContent = EnsureScrollableVerticalList(merchant.transform, "BuyListPanel", "BuyListContent",
                    new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.78f), 8f, out var buyListRoot);
                var sellListContent = EnsureScrollableVerticalList(merchant.transform, "SellListPanel", "SellListContent",
                    new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.78f), 8f, out var sellListRoot);
                sellListRoot.SetActive(false);

                var coinsTxt = EnsureChildText(merchant.transform, "WalletCoinsText", "0 Coins", 18f, new Vector2(75f, 295f), new Vector2(240f, 36f));
                SetRectPosition(coinsTxt.gameObject, new Vector2(75f, 295f), new Vector2(240f, 36f));

                var so = new SerializedObject(merchUI);
                SetRef(so, "windowRoot", merchant);
                SetRef(so, "walletCoinsText", coinsTxt);
                SetRef(so, "buyTabButton", shopBtn);
                SetRef(so, "sellTabButton", sellTabBtn);
                SetRef(so, "closeButton", xBtn);
                SetRef(so, "buyListRoot", buyListRoot);
                SetRef(so, "buyListParent", buyListContent);
                SetRef(so, "buyRowTemplate", buyForm);
                SetRef(so, "sellListRoot", sellListRoot);
                SetRef(so, "sellListParent", sellListContent);
                SetRef(so, "sellRowTemplate", sellForm);
                so.ApplyModifiedProperties();
                merchant.SetActive(false);
            }

            // Requirement #6: NPCVillager Invoice / Bill layout (1..5 rows cloned from SellForm, horizontal divider line, Total Reward, Accept/Decline)
            var villager = FindInactive("NPCVillager");
            if (villager != null)
            {
                DestroyChildIfExists(villager.transform, "NextOrderBtn");
                DestroyChildIfExists(villager.transform, "RewardText");

                var vUI = villager.GetComponent<VillagerOrderUI>() ?? villager.AddComponent<VillagerOrderUI>();
                var titleT = EnsureChildText(villager.transform, "VillagerTitle", "HOA DON DAN LANG", 20f, new Vector2(0f, 290f), new Vector2(380f, 36f));
                SetRectPosition(titleT.gameObject, new Vector2(0f, 290f), new Vector2(380f, 36f));

                var lineTemplate = FindChild(villager, "SellForm");
                if (lineTemplate != null)
                {
                    if (lineTemplate.transform.parent != villager.transform) lineTemplate.transform.SetParent(villager.transform, false);
                    CenterTemplateRect(lineTemplate, new Vector2(550f, 96f));
                    lineTemplate.SetActive(false);
                }

                var invoiceContent = EnsureScrollableVerticalList(villager.transform, "InvoiceLinesPanel", "InvoiceLinesContent",
                    new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.78f), 6f, out _);

                var dividerTf = villager.transform.Find("DividerLine");
                GameObject dividerGo;
                if (dividerTf == null)
                {
                    dividerGo = new GameObject("DividerLine", typeof(RectTransform), typeof(Image));
                    dividerGo.transform.SetParent(villager.transform, false);
                }
                else dividerGo = dividerTf.gameObject;
                SetRectPosition(dividerGo, new Vector2(0f, -150f), new Vector2(540f, 4f));
                dividerGo.GetComponent<Image>().color = new Color(0.86f, 0.78f, 0.58f, 0.92f);

                var totalRewardTxt = EnsureChildText(villager.transform, "TotalRewardText", "Total Reward: 0 Coins", 20f,
                    new Vector2(0f, -188f), new Vector2(540f, 40f));
                SetRectPosition(totalRewardTxt.gameObject, new Vector2(0f, -188f), new Vector2(540f, 40f));
                totalRewardTxt.fontStyle = FontStyles.Bold;

                var so = new SerializedObject(vUI);
                SetRef(so, "windowRoot", villager);
                SetRef(so, "villagerTitleText", titleT);
                SetRef(so, "invoiceLinesParent", invoiceContent);
                SetRef(so, "lineRowTemplate", lineTemplate);
                SetRef(so, "totalRewardText", totalRewardTxt);
                SetRef(so, "acceptSellButton", FindChildComponent<Button>(villager, "AcceptBtn"));
                SetRef(so, "declineButton", FindChildComponent<Button>(villager, "DeclineBtn"));
                SetRef(so, "closeButton", FindChildComponent<Button>(villager, "XBtn"));
                so.ApplyModifiedProperties();
                villager.SetActive(false);
            }
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            var tf = parent != null ? parent.Find(childName) : null;
            if (tf != null) Object.DestroyImmediate(tf.gameObject);
        }

        private static void CenterTemplateRect(GameObject template, Vector2 size)
        {
            var rt = template.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
        }

        private static Transform EnsureScrollableVerticalList(Transform parent, string panelName, string contentName,
            Vector2 anchorMin, Vector2 anchorMax, float spacing, out GameObject panelRoot)
        {
            var existing = parent.Find(panelName);
            if (existing == null)
            {
                panelRoot = new GameObject(panelName, typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
                panelRoot.transform.SetParent(parent, false);
            }
            else panelRoot = existing.gameObject;

            var prt = panelRoot.GetComponent<RectTransform>();
            prt.anchorMin = anchorMin;
            prt.anchorMax = anchorMax;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            var bg = panelRoot.GetComponent<Image>() ?? panelRoot.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.04f);
            if (panelRoot.GetComponent<RectMask2D>() == null) panelRoot.AddComponent<RectMask2D>();
            var scroll = panelRoot.GetComponent<ScrollRect>() ?? panelRoot.AddComponent<ScrollRect>();

            var contentTf = panelRoot.transform.Find(contentName);
            GameObject contentGo;
            if (contentTf == null)
            {
                contentGo = new GameObject(contentName, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                contentGo.transform.SetParent(panelRoot.transform, false);
            }
            else contentGo = contentTf.gameObject;

            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 0f);

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>() ?? contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childForceExpandWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>() ?? contentGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = prt;
            scroll.content = crt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 24f;
            return contentGo.transform;
        }

        private static void WireWorldInteractPrompt()
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            var promptGo = FindChild(canvas, "WorldInteractPrompt");
            if (promptGo == null)
            {
                promptGo = new GameObject("WorldInteractPrompt", typeof(RectTransform), typeof(Image), typeof(Button), typeof(WorldInteractPromptUI));
                promptGo.transform.SetParent(canvas.transform, false);
                var rt = promptGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 118f);
                rt.sizeDelta = new Vector2(460f, 42f);
                promptGo.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.18f, 0.88f);
            }
            else if (promptGo.GetComponent<WorldInteractPromptUI>() == null)
            {
                promptGo.AddComponent<WorldInteractPromptUI>();
            }

            var txt = EnsureChildText(promptGo.transform, "PromptText", "Nhan [E] de tuong tac", 16f, Vector2.zero, new Vector2(440f, 34f));
            var comp = promptGo.GetComponent<WorldInteractPromptUI>();
            var so = new SerializedObject(comp);
            SetRef(so, "promptRoot", promptGo);
            SetRef(so, "promptText", txt);
            SetRef(so, "actionButton", EnsureButtonOnGraphic(promptGo));
            so.ApplyModifiedProperties();
            promptGo.SetActive(false);
        }

        private static void WireBuildingQuickBar()
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            var dock = FindChild(canvas, "BuildingQuickBar");
            if (dock == null)
            {
                dock = new GameObject("BuildingQuickBar", typeof(RectTransform), typeof(BuildingQuickBarUI));
                dock.transform.SetParent(canvas.transform, false);
                var rt = dock.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -12f);
                rt.sizeDelta = new Vector2(760f, 82f);
            }
            else
            {
                if (dock.GetComponent<BuildingQuickBarUI>() == null) dock.AddComponent<BuildingQuickBarUI>();
                dock.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 82f);
            }

            var toggleBtn = EnsureChildButton(dock.transform, "ToggleDockBtn", "Cac Nha [An ▼]", new Vector2(0f, 22f), new Vector2(180f, 30f), new Color(0.18f, 0.24f, 0.30f, 0.92f));
            var toggleLabel = toggleBtn.GetComponentInChildren<TMP_Text>();

            var bodyTf = dock.transform.Find("ButtonsRow");
            GameObject bodyGo;
            if (bodyTf == null)
            {
                bodyGo = new GameObject("ButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                bodyGo.transform.SetParent(dock.transform, false);
                var brt = bodyGo.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(1f, 0.56f);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                var hlg = bodyGo.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 6f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
            }
            else
            {
                bodyGo = bodyTf.gameObject;
            }

            // Requirement #8: remove portable Backpack button (only 10-slot Hotbar + containers exist)
            DestroyChildIfExists(bodyGo.transform, "Btn_Inventory");

            var bChest = MakeQuickBtn(bodyGo.transform, "Btn_Chest", "Ruong", new Color(0.45f, 0.30f, 0.16f, 0.94f));
            var bWindmill = MakeQuickBtn(bodyGo.transform, "Btn_Windmill", "Coi Xay", new Color(0.24f, 0.45f, 0.28f, 0.94f));
            var bSilo = MakeQuickBtn(bodyGo.transform, "Btn_Silo", "Silo", new Color(0.55f, 0.40f, 0.16f, 0.94f));
            var bStorage = MakeQuickBtn(bodyGo.transform, "Btn_Storage", "Nha Kho", new Color(0.24f, 0.38f, 0.55f, 0.94f));
            var bGreenhouse = MakeQuickBtn(bodyGo.transform, "Btn_Greenhouse", "Nha Kinh", new Color(0.18f, 0.52f, 0.36f, 0.94f));
            var bHouse = MakeQuickBtn(bodyGo.transform, "Btn_House", "Nha Chinh", new Color(0.44f, 0.28f, 0.50f, 0.94f));
            var bMerchant = MakeQuickBtn(bodyGo.transform, "Btn_Merchant", "Shop [M]", new Color(0.60f, 0.32f, 0.20f, 0.94f));
            var bVillager = MakeQuickBtn(bodyGo.transform, "Btn_Villager", "Don [V]", new Color(0.36f, 0.44f, 0.24f, 0.94f));

            var quickComp = dock.GetComponent<BuildingQuickBarUI>();
            var so = new SerializedObject(quickComp);
            SetRef(so, "toggleBarButton", toggleBtn);
            SetRef(so, "toggleBarLabel", toggleLabel);
            SetRef(so, "buttonsContainer", bodyGo);
            SetBool(so, "startExpanded", true);
            SetRef(so, "inventoryButton", null);
            SetRef(so, "chestButton", bChest);
            SetRef(so, "windmillButton", bWindmill);
            SetRef(so, "siloButton", bSilo);
            SetRef(so, "storageButton", bStorage);
            SetRef(so, "greenhouseButton", bGreenhouse);
            SetRef(so, "houseSleepButton", bHouse);
            SetRef(so, "merchantButton", bMerchant);
            SetRef(so, "villagerButton", bVillager);
            so.ApplyModifiedProperties();
        }

        private static Button MakeQuickBtn(Transform parent, string name, string label, Color bg)
        {
            var btn = EnsureChildButton(parent, name, label, Vector2.zero, new Vector2(84f, 34f), bg);
            var tmp = btn.GetComponentInChildren<TMP_Text>();
            if (tmp != null) tmp.fontSize = 13f;
            return btn;
        }

        private static void EnsureWorldNpcs()
        {
            // Requirement #7: Remove dual static NPCs so Merchant & Villager NEVER appear at the same time.
            var oldMerch = FindInactive("NPC_Merchant_Lily");
            if (oldMerch != null) Object.DestroyImmediate(oldMerch);
            var oldElder = FindInactive("NPC_Mayor_Elder");
            if (oldElder != null) Object.DestroyImmediate(oldElder);

            var houseGo = FindInactive("Player_House");
            Transform houseTf = houseGo != null ? houseGo.transform : null;

            var visitorGo = FindInactive("NPC_Visitor");
            if (visitorGo == null)
            {
                visitorGo = new GameObject("NPC_Visitor", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(NpcInteractable), typeof(NpcVisitorManager));
            }
            else
            {
                if (visitorGo.GetComponent<SpriteRenderer>() == null) visitorGo.AddComponent<SpriteRenderer>();
                EnsureTriggerCollider2D(visitorGo);
                if (visitorGo.GetComponent<NpcInteractable>() == null) visitorGo.AddComponent<NpcInteractable>();
                if (visitorGo.GetComponent<NpcVisitorManager>() == null) visitorGo.AddComponent<NpcVisitorManager>();
            }

            var box = visitorGo.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = new Vector2(1.5f, 1.5f);
                box.isTrigger = true;
            }

            var sr = visitorGo.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null)
            {
                var charSprites = LoadSprites("Assets/Sprites/girl_idle.png");
                if (charSprites == null || charSprites.Length == 0)
                {
                    charSprites = LoadSprites(SpritePackRoot + "Characters/Basic Charakter Spritesheet.png");
                }
                if (charSprites != null && charSprites.Length > 0) sr.sprite = charSprites[0];
                sr.sortingOrder = 6;
            }

            var interactable = visitorGo.GetComponent<NpcInteractable>();
            interactable.Configure("npc_merchant_lily", NpcRoleType.Merchant);

            var mgr = visitorGo.GetComponent<NpcVisitorManager>();
            var mgrSo = new SerializedObject(mgr);
            SetRef(mgrSo, "visitorInteractable", interactable);
            SetRef(mgrSo, "visitorRenderer", sr);
            SetRef(mgrSo, "playerHouseTransform", houseTf);
            SetFloat(mgrSo, "walkSpeed", 2.6f);
            mgrSo.ApplyModifiedProperties();
        }

        private static void EnsureStarterPlots()
        {
            var existing = Object.FindObjectsByType<CropPlot>(FindObjectsInactive.Include);
            var dirtSprites = LoadSprites(SpritePackRoot + "Tilesets/Tilled_Dirt_v2.png");
            Sprite tilled = dirtSprites != null && dirtSprites.Length > 0 ? dirtSprites[0] : null;
            Sprite empty = dirtSprites != null && dirtSprites.Length > 1 ? dirtSprites[1] : tilled;

            if (existing.Length > 0)
            {
                foreach (var p in existing)
                {
                    AssignPlotSprites(p, empty, tilled);
                }
                return;
            }

            var plotParent = FindInactive("Plot");
            if (plotParent == null) return;

            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    int idx = row * 3 + col + 1;
                    var go = new GameObject($"CropPlot_0{idx}", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(CropPlot));
                    go.transform.SetParent(plotParent.transform, false);
                    go.transform.localPosition = new Vector3(col * 1.1f, -row * 1.1f, 0f);
                    var col2d = go.GetComponent<BoxCollider2D>();
                    col2d.size = new Vector2(0.95f, 0.95f);
                    col2d.isTrigger = true;
                    var cp = go.GetComponent<CropPlot>();
                    var cSo = new SerializedObject(cp);
                    SetStr(cSo, "plotId", $"farm_plot_0{idx}");
                    cSo.ApplyModifiedProperties();
                    AssignPlotSprites(cp, empty, tilled);
                }
            }
        }

        private static void AssignPlotSprites(CropPlot cp, Sprite empty, Sprite tilled)
        {
            var sr = cp.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (sr.sprite == null && empty != null) sr.sprite = empty;
                sr.sortingOrder = Mathf.Max(sr.sortingOrder, 3);
            }
            var so = new SerializedObject(cp);
            if (empty != null) SetRef(so, "emptySoilSprite", empty);
            if (tilled != null) SetRef(so, "tilledSoilSprite", tilled);
            SetRef(so, "soilRenderer", sr);
            so.ApplyModifiedProperties();
        }

        // ==================== HELPERS ====================

        private static Transform EnsureContainerSlotsGrid(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                EnsureGridLayout(existing.gameObject, new Vector2(75f, 75f), new Vector2(8f, 8f));
                return existing;
            }
            var go = new GameObject(name, typeof(RectTransform), typeof(GridLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.16f);
            rt.anchorMax = new Vector2(0.92f, 0.72f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            EnsureGridLayout(go, new Vector2(75f, 75f), new Vector2(8f, 8f));
            return go.transform;
        }

        private static GameObject EnsureHorizontalTabBar(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
                go.transform.SetParent(parent, false);
            }
            else go = existing.gameObject;

            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var hlg = go.GetComponent<HorizontalLayoutGroup>() ?? go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            return go;
        }

        private static GameObject EnsureChildPanel(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.18f, 0.16f, 0.22f, 0.9f);
            return go;
        }

        private static Slider EnsureSliderRow(Transform parent, string name, string label, Vector2 pos, float min, float max, float val)
        {
            var existing = parent.Find(name);
            GameObject row;
            if (existing == null)
            {
                row = new GameObject(name, typeof(RectTransform));
                row.transform.SetParent(parent, false);
            }
            else row = existing.gameObject;

            SetRectPosition(row, pos, new Vector2(440f, 38f));
            EnsureChildText(row.transform, "Label", label, 15f, new Vector2(-120f, 0f), new Vector2(180f, 30f));

            var sliderTf = row.transform.Find("Slider");
            Slider slider;
            if (sliderTf == null)
            {
                var sGo = new GameObject("Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
                sGo.transform.SetParent(row.transform, false);
                SetRectPosition(sGo, new Vector2(90f, 0f), new Vector2(220f, 22f));
                sGo.GetComponent<Image>().color = new Color(0.20f, 0.20f, 0.24f, 1f);

                var fillArea = new GameObject("FillArea", typeof(RectTransform));
                fillArea.transform.SetParent(sGo.transform, false);
                var faRt = fillArea.GetComponent<RectTransform>();
                faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one; faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;

                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                fill.transform.SetParent(fillArea.transform, false);
                var fRt = fill.GetComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
                fill.GetComponent<Image>().color = new Color(0.32f, 0.72f, 0.36f, 1f);

                var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
                handle.transform.SetParent(sGo.transform, false);
                var hRt = handle.GetComponent<RectTransform>();
                hRt.sizeDelta = new Vector2(20f, 26f);
                handle.GetComponent<Image>().color = Color.white;

                slider = sGo.GetComponent<Slider>();
                slider.fillRect = fRt;
                slider.handleRect = hRt;
                slider.targetGraphic = handle.GetComponent<Image>();
            }
            else slider = sliderTf.GetComponent<Slider>();

            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            return slider;
        }

        private static Toggle EnsureToggleRow(Transform parent, string name, string label, Vector2 pos, bool defaultVal)
        {
            var existing = parent.Find(name);
            GameObject go;
            if (existing == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
                go.transform.SetParent(parent, false);
                SetRectPosition(go, pos, new Vector2(380f, 34f));

                var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(go.transform, false);
                SetRectPosition(bg, new Vector2(-150f, 0f), new Vector2(26f, 26f));
                bg.GetComponent<Image>().color = new Color(0.24f, 0.24f, 0.28f, 1f);

                var check = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
                check.transform.SetParent(bg.transform, false);
                SetRectPosition(check, Vector2.zero, new Vector2(18f, 18f));
                check.GetComponent<Image>().color = new Color(0.28f, 0.80f, 0.36f, 1f);

                var tg = go.GetComponent<Toggle>();
                tg.targetGraphic = bg.GetComponent<Image>();
                tg.graphic = check.GetComponent<Image>();
            }
            else go = existing.gameObject;

            EnsureChildText(go.transform, "Label", label, 15f, new Vector2(25f, 0f), new Vector2(300f, 30f));
            var toggle = go.GetComponent<Toggle>();
            toggle.isOn = defaultVal;
            return toggle;
        }

        private static void EnsureGridLayout(GameObject go, Vector2 cellSize, Vector2 spacing)
        {
            var grid = go.GetComponent<GridLayoutGroup>() ?? go.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = spacing;
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.childAlignment = TextAnchor.UpperLeft;
        }

        private static void EnsureHorizontalLayout(GameObject go, float spacing)
        {
            var hlg = go.GetComponent<HorizontalLayoutGroup>() ?? go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childAlignment = TextAnchor.MiddleCenter;
        }

        private static void WireWorldContainer(string goName, ContainerType type)
        {
            var go = FindInactive(goName);
            if (go == null) return;
            var comp = go.GetComponent<ContainerInteractable>() ?? go.AddComponent<ContainerInteractable>();
            var so = new SerializedObject(comp);
            SetEnum(so, "containerType", (int)type);
            so.ApplyModifiedProperties();
            EnsureTriggerCollider2D(go);
        }

        private static void EnsureTriggerCollider2D(GameObject go)
        {
            var col = go.GetComponent<Collider2D>();
            if (col == null)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.5f, 1.5f);
                box.isTrigger = true;
            }
            else col.isTrigger = true;
        }

        private static TMP_InputField EnsureInputField(GameObject container, string childName, string placeholderText, bool isPassword)
        {
            if (container == null) return null;
            var existing = container.GetComponentInChildren<TMP_InputField>(true);
            if (existing != null) return existing;

            var input = container.AddComponent<TMP_InputField>();
            var img = container.GetComponent<Image>();
            if (img != null) input.targetGraphic = img;

            var areaGo = new GameObject(childName + "_Area", typeof(RectTransform), typeof(RectMask2D));
            areaGo.transform.SetParent(container.transform, false);
            var areaRt = areaGo.GetComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(10f, 4f);
            areaRt.offsetMax = new Vector2(-10f, -4f);

            var phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            phGo.transform.SetParent(areaGo.transform, false);
            var phRt = phGo.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one; phRt.sizeDelta = Vector2.zero;
            var phTmp = phGo.GetComponent<TextMeshProUGUI>();
            phTmp.text = placeholderText;
            phTmp.fontSize = 18f;
            phTmp.color = new Color(0.55f, 0.55f, 0.55f, 0.8f);
            phTmp.alignment = TextAlignmentOptions.MidlineLeft;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(areaGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one; txtRt.sizeDelta = Vector2.zero;
            var txtTmp = txtGo.GetComponent<TextMeshProUGUI>();
            txtTmp.fontSize = 18f;
            txtTmp.color = Color.black;
            txtTmp.alignment = TextAlignmentOptions.MidlineLeft;

            input.textViewport = areaRt;
            input.placeholder = phTmp;
            input.textComponent = txtTmp;
            input.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            return input;
        }

        private static Button EnsureButtonOnGraphic(GameObject go)
        {
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            var g = go.GetComponent<Graphic>();
            if (g != null) btn.targetGraphic = g;
            return btn;
        }

        private static Button EnsureChildButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                var btn = existing.GetComponent<Button>() ?? existing.gameObject.AddComponent<Button>();
                var g = existing.GetComponent<Graphic>();
                if (g != null) btn.targetGraphic = g;
                return btn;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            SetRectPosition(go, anchoredPos, size);
            go.GetComponent<Image>().color = bgColor;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero;
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 16f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return go.GetComponent<Button>();
        }

        private static TMP_Text EnsureChildText(Transform parent, string name, string defaultText, float fontSize, Vector2 anchoredPos, Vector2 size)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.GetComponent<TMP_Text>() ?? existing.gameObject.AddComponent<TextMeshProUGUI>();

            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            SetRectPosition(go, anchoredPos, size);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private static void SetRectPosition(GameObject go, Vector2 anchoredPos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = size;
            }
        }

        private static Sprite[] LoadSprites(string assetPath)
        {
            var objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new List<Sprite>();
            if (objs != null)
            {
                foreach (var o in objs)
                {
                    if (o is Sprite sp) list.Add(sp);
                }
            }
            return list.ToArray();
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            int idx = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, idx);
            string name = folderPath.Substring(idx + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void RemoveAllMissingScriptsInActiveScene()
        {
            int removed = 0;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!go.scene.IsValid()) continue;
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (count > 0)
                {
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                    removed += count;
                }
            }
            if (removed > 0) Debug.Log($"[FarmLife] Removed {removed} missing script component(s) cleanly.");
        }

        private static GameObject FindInactive(string name)
        {
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].scene.IsValid() && all[i].name == name) return all[i];
            }
            return null;
        }

        private static GameObject FindChild(GameObject parent, string childName)
        {
            if (parent == null) return null;
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == childName) return t.gameObject;
            }
            return null;
        }

        private static T FindChildComponent<T>(GameObject parent, string childName) where T : Component
        {
            var go = FindChild(parent, childName);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static void WriteObjectList<T>(SerializedProperty prop, List<T> items) where T : Object
        {
            if (prop == null) return;
            prop.ClearArray();
            for (int i = 0; i < items.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void SetRef(SerializedObject so, string propName, Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = value;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }

        private static void SetStr(SerializedObject so, string propName, string value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.stringValue = value;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }

        private static void SetBool(SerializedObject so, string propName, bool value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.boolValue = value;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }

        private static void SetInt(SerializedObject so, string propName, int value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.intValue = value;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }

        private static void SetLong(SerializedObject so, string propName, long value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.longValue = value;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }

        private static void SetFloat(SerializedObject so, string propName, float value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue = value;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }

        private static void SetEnum(SerializedObject so, string propName, int index)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.enumValueIndex = index;
            else Debug.LogWarning($"[FarmLife] SerializedProperty '{propName}' not found on {so.targetObject?.GetType().Name}");
        }
    }
}
#endif
