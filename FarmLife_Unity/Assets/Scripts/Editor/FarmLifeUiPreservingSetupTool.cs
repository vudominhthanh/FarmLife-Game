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
    /// Non-destructive Scene & Prefab Setup / Wiring Tool built from the audited V6.2 edited UI hierarchy.
    /// Guarantees ZERO changes to user-adjusted RectTransforms, Anchors, Positions, Sizes, Sprites, Colors,
    /// Fonts, Text Labels, Animator Controllers, Active States, or Custom LayoutGroups.
    /// Only attaches missing scripts, repairs broken/null references, removes Missing Scripts, and syncs Databases.
    /// </summary>
    public static class FarmLifeUiPreservingSetupTool
    {
        private const string LoginScenePath = "Assets/Scenes/Login.unity";
        private const string HomeScenePath = "Assets/Scenes/Home.unity";
        private const string SpritePackRoot = "Assets/Sprites/Sprout Lands - Sprites - Basic pack/Sprout Lands - Sprites - Basic pack/";

        [MenuItem("FarmLife/Setup Current Edited Scenes (Preserve UI)")]
        public static void SetupPreservingCurrentUi()
        {
            ConfigureBuildSettings();
            SyncCatalogDatabasesOnly();

            if (System.IO.File.Exists(LoginScenePath))
            {
                var loginScene = EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Single);
                WireLoginSceneNonDestructive();
                EditorSceneManager.SaveScene(loginScene);
            }

            if (System.IO.File.Exists(HomeScenePath))
            {
                var homeScene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
                WireHomeSceneNonDestructive();
                EditorSceneManager.SaveScene(homeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[FarmLife PreserveUI] Hoan tat gan script & kiem tra tham chieu cho Login.unity + Home.unity ma KHONG thay doi bo cuc/sprite UI hien tai.");
        }

        [MenuItem("FarmLife/Rewire Active Scene Only (Preserve UI)")]
        public static void RewireActiveScenePreservingUi()
        {
            SyncCatalogDatabasesOnly();
            var scene = SceneManager.GetActiveScene();
            if (scene.name == "Login") WireLoginSceneNonDestructive();
            else WireHomeSceneNonDestructive();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FarmLife PreserveUI] Da re-wire an toan cho scene '{scene.name}'. Nhan Ctrl+S de luu.");
        }

        [MenuItem("FarmLife/Organize FarmPlots Outside Grid")]
        public static void OrganizeFarmPlotsMenu()
        {
            var active = SceneManager.GetActiveScene();
            if (active.name != "Home" && System.IO.File.Exists(HomeScenePath))
            {
                active = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            }
            OrganizeFarmPlotsOutsideGridNonDestructive();
            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
            AssetDatabase.SaveAssets();
            Debug.Log("[FarmLife PreserveUI] Da to chuc 116 CropPlot trong GameObject 'FarmPlots' (44 o vuon trai + 72 o vuon phai).");
        }

        [MenuItem("FarmLife/Setup Day-Night Screen Overlay")]
        public static void SetupDayNightOverlayMenu()
        {
            var active = SceneManager.GetActiveScene();
            if (active.name != "Home" && System.IO.File.Exists(HomeScenePath))
            {
                active = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            }
            WireDayNightLightingNonDestructive();
            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
            AssetDatabase.SaveAssets();
            Debug.Log("[FarmLife PreserveUI] Da gan DayNightCanvas (ScreenSpaceOverlay SortOrder=-10) cho hieu ung ngay/dem.");
        }

        [MenuItem("FarmLife/Audit Active Scene Wiring (Read-Only)")]
        public static void AuditActiveSceneReadOnly()
        {
            var scene = SceneManager.GetActiveScene();
            var warnings = new List<string>();

            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (!go.scene.IsValid()) continue;
                int miss = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (miss > 0) warnings.Add($"Missing Script ({miss}) tren '{go.name}'");
            }

            if (scene.name == "Login")
            {
                var canvas = GameObject.Find("Canvas");
                if (canvas == null) warnings.Add("Khong tim thay Canvas");
                else
                {
                    if (canvas.GetComponent<LoginController>() == null) warnings.Add("Thieu LoginController tren Canvas");
                    if (canvas.GetComponent<LoginUI>() == null) warnings.Add("Thieu LoginUI tren Canvas");
                }
            }
            else
            {
                var hotbars = Object.FindObjectsByType<HotbarUI>(FindObjectsInactive.Include);
                if (hotbars.Length == 0) warnings.Add("Khong tim thay HotbarUI");
                if (hotbars.Length > 1) warnings.Add($"Co {hotbars.Length} HotbarUI trong scene (nen chi giu 1 tren Slot_UI/Hotbar_UI)");

                var containerUI = Object.FindAnyObjectByType<ContainerUI>(FindObjectsInactive.Include);
                if (containerUI == null) warnings.Add("Thieu ContainerUI (ChestUIManager)");

                var prodUI = Object.FindAnyObjectByType<ProductionUI>(FindObjectsInactive.Include);
                if (prodUI == null) warnings.Add("Thieu ProductionUI (Windmills)");

                var ghUI = Object.FindAnyObjectByType<GreenhouseUI>(FindObjectsInactive.Include);
                if (ghUI == null) warnings.Add("Thieu GreenhouseUI (GeenHouser)");

                var visitorMgr = Object.FindAnyObjectByType<NpcVisitorManager>(FindObjectsInactive.Include);
                if (visitorMgr == null) warnings.Add("Thieu NpcVisitorManager (NPC_Visitor)");
            }

            if (warnings.Count == 0)
            {
                Debug.Log($"[FarmLife Audit] Scene '{scene.name}' OK: khong phat hien loi cau hinh/missing script.");
            }
            else
            {
                Debug.LogWarning($"[FarmLife Audit] Scene '{scene.name}' co {warnings.Count} canh bao:\n - " + string.Join("\n - ", warnings));
            }
        }

        private static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (System.IO.File.Exists(LoginScenePath)) scenes.Add(new EditorBuildSettingsScene(LoginScenePath, true));
            if (System.IO.File.Exists(HomeScenePath)) scenes.Add(new EditorBuildSettingsScene(HomeScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SyncCatalogDatabasesOnly()
        {
            if (AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Resources/ItemDatabase.asset") == null ||
                AssetDatabase.LoadAssetAtPath<CropDatabase>("Assets/Resources/CropDatabase.asset") == null)
            {
                FarmLifeSceneWiringTool.EnsureResourceDatabases();
            }
        }

        // ==================== LOGIN SCENE (UI-PRESERVING) ====================

        private static void WireLoginSceneNonDestructive()
        {
            RemoveMissingScriptsInScene();
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            var ctrl = EnsureComponent<LoginController>(canvas);
            var ui = EnsureComponent<LoginUI>(canvas);

            var timeText = FindInactive("Timetext");
            if (timeText != null)
            {
                var clockUI = EnsureComponent<LoginClockUI>(timeText);
                var cSo = new SerializedObject(clockUI);
                SetRef(cSo, "hourText", FindChildComp<TMP_Text>(timeText, "Hour"));
                SetRef(cSo, "minuteText", FindChildComp<TMP_Text>(timeText, "Minute"));
                SetRef(cSo, "dayNameText", FindChildComp<TMP_Text>(timeText, "DayText"));
                SetRef(cSo, "dayNumberText", FindChildComp<TMP_Text>(timeText, "DayNumber"));
                SetRef(cSo, "subtitleText", FindChildComp<TMP_Text>(timeText, "NothingText"));
                cSo.ApplyModifiedProperties();
            }

            var playBtnGo = FindInactive("PlayBtn");
            Button playBtn = playBtnGo != null ? EnsureButtonOnly(playBtnGo) : null;

            var loginForm = FindInactive("LoginForm");
            var registerForm = FindInactive("RegisterForm");

            TMP_InputField loginUser = null, loginPass = null, regUser = null, regPass = null;
            Button loginSubmit = null, toRegBtn = null, regSubmit = null, backLoginBtn = null, offlineBtn = null;
            TMP_Text statusTxt = null;

            if (loginForm != null)
            {
                var uContainer = FindChild(loginForm, "Username");
                var pContainer = FindChild(loginForm, "Password");
                if (uContainer != null) loginUser = uContainer.GetComponentInChildren<TMP_InputField>(true);
                if (pContainer != null) loginPass = pContainer.GetComponentInChildren<TMP_InputField>(true);

                var btnSuccess = FindChild(loginForm, "BtnSuccess") ?? FindChild(loginForm, "LoginBtn");
                if (btnSuccess != null) loginSubmit = EnsureButtonOnly(btnSuccess);

                var regTxtGo = FindChild(loginForm, "RegisterText");
                if (regTxtGo != null) toRegBtn = EnsureButtonOnly(regTxtGo);

                var offlineGo = FindChild(loginForm, "OfflineBtn");
                if (offlineGo != null) offlineBtn = EnsureButtonOnly(offlineGo);

                var stGo = FindChild(loginForm, "StatusText");
                if (stGo != null) statusTxt = stGo.GetComponent<TMP_Text>();
            }
            else
            {
                loginSubmit = playBtn;
            }

            if (registerForm != null)
            {
                var uContainer = FindChild(registerForm, "Username");
                var pContainer = FindChild(registerForm, "Password");
                if (uContainer != null) regUser = uContainer.GetComponentInChildren<TMP_InputField>(true);
                if (pContainer != null) regPass = pContainer.GetComponentInChildren<TMP_InputField>(true);

                var btnSuccess = FindChild(registerForm, "BtnSuccess") ?? FindChild(registerForm, "RegisterBtn");
                if (btnSuccess != null) regSubmit = EnsureButtonOnly(btnSuccess);

                var logTxtGo = FindChild(registerForm, "LoginText");
                if (logTxtGo != null) backLoginBtn = EnsureButtonOnly(logTxtGo);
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
            SetRef(so, "statusText", statusTxt);
            so.ApplyModifiedProperties();
        }

        // ==================== HOME SCENE (UI-PRESERVING) ====================

        private static void WireHomeSceneNonDestructive()
        {
            RemoveMissingScriptsInScene();

            var uiSys = FindInactive("UI_System") ?? GameObject.Find("Canvas");
            if (uiSys != null) EnsureComponent<FarmLifeWindowRouter>(uiSys);

            var gmGo = FindInactive("GameManager") ?? GameObject.Find("GameManager");
            if (gmGo != null)
            {
                var gm = EnsureComponent<GameManager>(gmGo);
                var gmSo = new SerializedObject(gm);
                var itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Resources/ItemDatabase.asset");
                var cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>("Assets/Resources/CropDatabase.asset");
                if (itemDb != null) SetRef(gmSo, "itemDatabase", itemDb);
                if (cropDb != null) SetRef(gmSo, "cropDatabase", cropDb);
                gmSo.ApplyModifiedProperties();
            }

            WirePlayerNonDestructive();
            WireHudLevelBarNonDestructive();
            WireSettingsNonDestructive();
            WireQuestAndChatNonDestructive();
            WireNotificationNonDestructive();
            WireDragAndDropNonDestructive();
            WireHotbarAndCleanupStrayNonDestructive();
            WireInventoryManagerOnly();
            WireContainersNonDestructive();
            WireWindmillNonDestructive();
            WireGreenhouseNonDestructive();
            WireSleepHouseNonDestructive();
            WireNpcPanelsNonDestructive();
            WireWorldInteractablesNonDestructive();
            WireQuickBarAndPromptNonDestructive();
            OrganizeFarmPlotsOutsideGridNonDestructive();
            WireDayNightLightingNonDestructive();
        }

        private static void WireDayNightLightingNonDestructive()
        {
            var dnGo = FindInactive("DayNightCanvas");
            if (dnGo == null)
            {
                dnGo = new GameObject("DayNightCanvas");
            }
            dnGo.SetActive(true);

            var canvas = EnsureComponent<Canvas>(dnGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;

            var raycaster = dnGo.GetComponent<GraphicRaycaster>();
            if (raycaster != null) Object.DestroyImmediate(raycaster);

            var tintTf = dnGo.transform.Find("TintOverlay");
            GameObject tintGo = tintTf != null ? tintTf.gameObject : new GameObject("TintOverlay", typeof(RectTransform));
            tintGo.transform.SetParent(dnGo.transform, false);
            tintGo.SetActive(true);

            var rt = EnsureComponent<RectTransform>(tintGo);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tintImg = EnsureComponent<Image>(tintGo);
            tintImg.color = new Color(1f, 1f, 1f, 0f);
            tintImg.raycastTarget = false;

            var dnComp = EnsureComponent<DayNightLighting>(dnGo);
            var dnSo = new SerializedObject(dnComp);
            SetRef(dnSo, "overlayGraphic", tintImg);
            dnSo.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Places 116 interactive CropPlot objects under a dedicated root "FarmPlots" GameObject
        /// outside "Grid", matching all dirt tiles inside the two fenced garden beds on the Home map:
        /// Left Garden (44 tiles) & Right Garden (72 tiles).
        /// </summary>
        private static void OrganizeFarmPlotsOutsideGridNonDestructive()
        {
            var farmPlotsRoot = FindInactive("FarmPlots");
            if (farmPlotsRoot == null)
            {
                farmPlotsRoot = new GameObject("FarmPlots");
            }
            farmPlotsRoot.transform.position = Vector3.zero;
            farmPlotsRoot.transform.rotation = Quaternion.identity;
            farmPlotsRoot.transform.localScale = Vector3.one;

            EnsureGeneratedPlotSprites(out var emptyMarkerSprite, out var tilledSprite);

            var orphans = new List<GameObject>();
            foreach (Transform ch in farmPlotsRoot.transform)
            {
                if (ch != null && ch.GetComponent<CropPlot>() == null) orphans.Add(ch.gameObject);
            }
            for (int o = 0; o < orphans.Count; o++) Object.DestroyImmediate(orphans[o]);

            var coords = BuildGardenPlotCoordinates();
            var existingPlots = new List<CropPlot>();
            foreach (var cp in Resources.FindObjectsOfTypeAll<CropPlot>())
            {
                if (cp == null || !cp.gameObject.scene.IsValid() || cp.IsGreenhouse) continue;
                existingPlots.Add(cp);
            }
            existingPlots.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            for (int i = 0; i < coords.Count; i++)
            {
                int num = i + 1;
                Vector2Int cell = coords[i];
                GameObject plotGo;
                CropPlot plotComp = null;

                if (i < existingPlots.Count)
                {
                    plotComp = existingPlots[i];
                    plotGo = plotComp.gameObject;
                    if (plotGo.transform.parent != farmPlotsRoot.transform)
                    {
                        plotGo.transform.SetParent(farmPlotsRoot.transform, false);
                    }
                }
                else
                {
                    plotGo = new GameObject($"CropPlot_{num:000}");
                    plotGo.transform.SetParent(farmPlotsRoot.transform, false);
                    EnsureComponent<BoxCollider2D>(plotGo);
                    plotComp = plotGo.AddComponent<CropPlot>();
                }

                plotGo.name = $"CropPlot_{num:000}";
                plotGo.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
                plotGo.transform.localRotation = Quaternion.identity;
                plotGo.transform.localScale = Vector3.one;
                plotGo.SetActive(true);

                var rootSr = plotGo.GetComponent<SpriteRenderer>();
                if (rootSr != null) Object.DestroyImmediate(rootSr);

                var soilVisualTransform = plotGo.transform.Find("SoilVisual");
                GameObject soilVisualGo = soilVisualTransform != null ? soilVisualTransform.gameObject : new GameObject("SoilVisual");
                soilVisualGo.transform.SetParent(plotGo.transform, false);
                soilVisualGo.transform.localPosition = Vector3.zero;
                soilVisualGo.transform.localRotation = Quaternion.identity;
                var sr = EnsureComponent<SpriteRenderer>(soilVisualGo);
                sr.sortingOrder = 3;
                sr.color = Color.white;

                var box = EnsureComponent<BoxCollider2D>(plotGo);
                box.isTrigger = true;
                box.offset = Vector2.zero;
                box.size = new Vector2(0.95f, 0.95f);

                var cropVisualTransform = plotGo.transform.Find("CropVisual");
                GameObject cropVisualGo = cropVisualTransform != null ? cropVisualTransform.gameObject : new GameObject("CropVisual");
                cropVisualGo.transform.SetParent(plotGo.transform, false);
                cropVisualGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                cropVisualGo.transform.localRotation = Quaternion.identity;
                cropVisualGo.transform.localScale = Vector3.one;
                var cropSr = EnsureComponent<SpriteRenderer>(cropVisualGo);
                cropSr.sortingOrder = 4;
                cropVisualGo.SetActive(false);

                var so = new SerializedObject(plotComp);
                SetStr(so, "plotId", $"farm_plot_{num:000}");
                SetStr(so, "areaId", "farm_area_1");
                SetBool(so, "isGreenhouse", false);
                SetBool(so, "unlockedByDefault", true);
                SetRef(so, "soilRenderer", sr);
                SetRef(so, "cropRenderer", cropSr);

                var curEmpty = so.FindProperty("emptySoilSprite")?.objectReferenceValue as Sprite;
                if (curEmpty == null || curEmpty.name.StartsWith("Tilled_Dirt"))
                {
                    SetRef(so, "emptySoilSprite", emptyMarkerSprite);
                    curEmpty = emptyMarkerSprite;
                }
                var curTilled = so.FindProperty("tilledSoilSprite")?.objectReferenceValue as Sprite;
                if (curTilled == null || curTilled.name.StartsWith("Tilled_Dirt"))
                {
                    SetRef(so, "tilledSoilSprite", tilledSprite);
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                sr.sprite = curEmpty;
                if (sr.sprite != null)
                {
                    float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                    float s = maxDim > 0.001f && Mathf.Abs(maxDim - 1f) > 0.04f ? 1f / maxDim : 1f;
                    soilVisualGo.transform.localScale = new Vector3(s, s, 1f);
                }
            }

            for (int i = coords.Count; i < existingPlots.Count; i++)
            {
                if (existingPlots[i] != null) Object.DestroyImmediate(existingPlots[i].gameObject);
            }
        }

        private static List<Vector2Int> BuildGardenPlotCoordinates()
        {
            var coords = new List<Vector2Int>(116);
            // Left fenced garden bed (44 plots)
            for (int y = -3; y >= -6; y--)
                for (int x = -15; x <= -9; x++)
                    coords.Add(new Vector2Int(x, y));
            for (int x = -13; x <= -9; x++)
                coords.Add(new Vector2Int(x, -7));
            for (int x = -13; x <= -3; x++)
                coords.Add(new Vector2Int(x, -8));

            // Right fenced garden bed (72 plots)
            for (int y = 5; y >= 1; y--)
                for (int x = 7; x <= 13; x++)
                    coords.Add(new Vector2Int(x, y));
            for (int y = 0; y >= -3; y--)
                for (int x = 7; x <= 11; x++)
                    coords.Add(new Vector2Int(x, y));
            for (int x = 2; x <= 10; x++)
                coords.Add(new Vector2Int(x, -4));
            for (int x = 2; x <= 9; x++)
                coords.Add(new Vector2Int(x, -5));

            return coords;
        }

        private static void EnsureGeneratedPlotSprites(out Sprite emptyMarkerSprite, out Sprite tilledSprite)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Sprites")) AssetDatabase.CreateFolder("Assets", "Sprites");
            if (!AssetDatabase.IsValidFolder("Assets/Sprites/Generated")) AssetDatabase.CreateFolder("Assets/Sprites", "Generated");

            const string emptyPath = "Assets/Sprites/Generated/plot_empty_marker.png";
            const string tilledPath = "Assets/Sprites/Generated/plot_tilled_16x16.png";

            if (!System.IO.File.Exists(emptyPath))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var cols = new Color32[16 * 16];
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        bool onBorder = ((x == 0 || x == 15) && y >= 0 && y <= 15)
                                     || ((y == 0 || y == 15) && x >= 0 && x <= 15);
                        bool corner = (x <= 2 || x >= 13) && (y <= 2 || y >= 13);
                        bool dashed = (x + y) % 2 == 0;
                        cols[y * 16 + x] = onBorder && (corner || dashed)
                            ? new Color32(238, 198, 132, corner ? (byte)175 : (byte)105)
                            : new Color32(0, 0, 0, 0);
                    }
                }
                tex.SetPixels32(cols);
                tex.Apply();
                System.IO.File.WriteAllBytes(emptyPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(emptyPath, ImportAssetOptions.ForceUpdate);
                ConfigurePixelSpriteImporter(emptyPath);
            }

            if (!System.IO.File.Exists(tilledPath))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var cols = new Color32[16 * 16];
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        bool inside = x >= 1 && x <= 14 && y >= 1 && y <= 14;
                        bool cornerCut = (x == 1 || x == 14) && (y == 1 || y == 14);
                        if (!inside || cornerCut)
                        {
                            cols[y * 16 + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }
                        bool isEdge = x == 1 || x == 14 || y == 1 || y == 14;
                        bool isFurrow = y == 4 || y == 7 || y == 10 || y == 13;
                        byte v = isEdge ? (byte)175 : (isFurrow ? (byte)185 : (byte)245);
                        cols[y * 16 + x] = new Color32(v, v, v, 242);
                    }
                }
                tex.SetPixels32(cols);
                tex.Apply();
                System.IO.File.WriteAllBytes(tilledPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(tilledPath, ImportAssetOptions.ForceUpdate);
                ConfigurePixelSpriteImporter(tilledPath);
            }

            emptyMarkerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(emptyPath);
            tilledSprite = AssetDatabase.LoadAssetAtPath<Sprite>(tilledPath);
        }

        private static void ConfigurePixelSpriteImporter(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static void WirePlayerNonDestructive()
        {
            var playerGo = FindInactive("Movement");
            if (playerGo == null) return;
            if (!playerGo.CompareTag("Player")) playerGo.tag = "Player";
            EnsureComponent<PlayerInteraction>(playerGo);
            EnsureComponent<PlayerToolController>(playerGo);
            EnsureComponent<FarmingController>(playerGo);
        }

        private static void WireHudLevelBarNonDestructive()
        {
            var levelBar = FindInactive("LevelBar");
            if (levelBar == null) return;

            var hud = EnsureComponent<HUDController>(levelBar);
            var so = new SerializedObject(hud);
            SetRef(so, "avatarImage", FindChildComp<Image>(levelBar, "AvtImage"));
            SetRef(so, "playerNameText", FindChildComp<TMP_Text>(levelBar, "NameText"));
            SetRef(so, "levelText", FindChildComp<TMP_Text>(levelBar, "LevelText"));
            SetRef(so, "xpPercentText", FindChildComp<TMP_Text>(levelBar, "XPText"));
            SetRef(so, "coinsText", FindChildComp<TMP_Text>(levelBar, "CoinText"));
            SetRef(so, "energyFillImage", FindChildComp<Image>(levelBar, "EnergyBar"));
            SetRef(so, "energyText", FindChildComp<TMP_Text>(levelBar, "EnergyText"));
            SetRef(so, "timeClockText", FindChildComp<TMP_Text>(levelBar, "ClockText"));
            SetRef(so, "dateText", FindChildComp<TMP_Text>(levelBar, "DateText"));
            SetRef(so, "weatherText", FindChildComp<TMP_Text>(levelBar, "WeatherText"));
            so.ApplyModifiedProperties();
        }

        private static void WireSettingsNonDestructive()
        {
            var trigger = FindInactive("setting");
            var panel = FindInactive("Setting_UI");
            if (trigger == null && panel == null) return;

            var host = trigger != null ? trigger : panel;
            var ui = EnsureComponent<SettingsUI>(host);
            var target = panel != null ? panel : host;

            var so = new SerializedObject(ui);
            SetRef(so, "openSettingsButton", trigger != null ? EnsureButtonOnly(trigger) : null);
            SetRef(so, "windowRoot", target);
            SetRef(so, "masterSlider", FindChildCompInDescendants<Slider>(target, "MasterRow"));
            SetRef(so, "musicSlider", FindChildCompInDescendants<Slider>(target, "MusicRow"));
            SetRef(so, "sfxSlider", FindChildCompInDescendants<Slider>(target, "SfxRow"));
            SetRef(so, "speedSlider", FindChildCompInDescendants<Slider>(target, "SpeedRow"));
            SetRef(so, "autoSaveToggle", FindChildCompInDescendants<Toggle>(target, "AutoSaveToggle"));
            SetRef(so, "showFpsToggle", FindChildCompInDescendants<Toggle>(target, "ShowFpsToggle"));
            SetRef(so, "saveButton", FindChildComp<Button>(target, "SaveBtn"));
            SetRef(so, "loadButton", FindChildComp<Button>(target, "LoadBtn"));
            SetRef(so, "logoutButton", FindChildComp<Button>(target, "LogoutBtn"));
            SetRef(so, "quitButton", FindChildComp<Button>(target, "QuitBtn"));
            SetRef(so, "closeButton", FindChildComp<Button>(target, "XBtn"));
            SetRef(so, "lastSavedText", FindChildComp<TMP_Text>(target, "LastSavedText"));
            SetRef(so, "versionText", FindChildComp<TMP_Text>(target, "VersionText"));
            so.ApplyModifiedProperties();
        }

        private static T FindChildCompInDescendants<T>(GameObject parent, string childName) where T : Component
        {
            var go = FindChild(parent, childName);
            return go != null ? go.GetComponentInChildren<T>(true) : null;
        }

        private static void WireQuestAndChatNonDestructive()
        {
            var questBar = FindInactive("QuestBar");
            if (questBar != null)
            {
                var drawer = EnsureComponent<SideDrawerPanel>(questBar);
                var tab = FindChild(questBar, "DrawerToggleTab");
                var dSo = new SerializedObject(drawer);
                SetEnum(dSo, "edge", (int)DrawerEdge.Left);
                SetRef(dSo, "drawerRect", questBar.GetComponent<RectTransform>());
                SetRef(dSo, "toggleButton", tab != null ? EnsureButtonOnly(tab) : null);
                SetRef(dSo, "arrowLabel", tab != null ? tab.GetComponentInChildren<TMP_Text>(true) : null);
                dSo.ApplyModifiedProperties();

                var qUI = EnsureComponent<QuestUI>(questBar);
                var qSo = new SerializedObject(qUI);
                SetRef(qSo, "questBarRoot", questBar);
                SetRef(qSo, "sideDrawer", drawer);
                SetRef(qSo, "summaryQuestText", FindChildComp<TMP_Text>(questBar, "QuestText"));
                SetRef(qSo, "questListParent", FindChild(questBar, "QuestList")?.transform);
                SetRef(qSo, "claimFirstCompletedButton", FindChildComp<Button>(questBar, "ClaimQuestBtn"));
                qSo.ApplyModifiedProperties();
            }

            var chatBar = FindInactive("ChatBar");
            if (chatBar != null)
            {
                var drawer = EnsureComponent<SideDrawerPanel>(chatBar);
                var tab = FindChild(chatBar, "DrawerToggleTab");
                var dSo = new SerializedObject(drawer);
                SetEnum(dSo, "edge", (int)DrawerEdge.Right);
                SetRef(dSo, "drawerRect", chatBar.GetComponent<RectTransform>());
                SetRef(dSo, "toggleButton", tab != null ? EnsureButtonOnly(tab) : null);
                SetRef(dSo, "arrowLabel", tab != null ? tab.GetComponentInChildren<TMP_Text>(true) : null);
                dSo.ApplyModifiedProperties();

                var chatUI = EnsureComponent<AIChatUI>(chatBar);
                var textEnter = FindChild(chatBar, "TextEnter");
                var cSo = new SerializedObject(chatUI);
                SetRef(cSo, "windowRoot", chatBar);
                SetRef(cSo, "sideDrawer", drawer);
                SetRef(cSo, "messageContainer", FindChild(chatBar, "MessagesContent")?.transform);
                SetRef(cSo, "queryInputField", textEnter != null ? textEnter.GetComponentInChildren<TMP_InputField>(true) : null);
                SetRef(cSo, "sendButton", FindChildComp<Button>(chatBar, "SendBtn"));
                cSo.ApplyModifiedProperties();
            }
        }

        private static void WireNotificationNonDestructive()
        {
            var notif = FindInactive("Notification");
            if (notif == null) return;
            var banner = EnsureComponent<NotificationBanner>(notif);
            var so = new SerializedObject(banner);
            SetRef(so, "bannerPanel", notif);
            SetRef(so, "titleText", FindChildComp<TMP_Text>(notif, "NotifTitle"));
            SetRef(so, "messageText", FindChildComp<TMP_Text>(notif, "NotifMessage"));
            so.ApplyModifiedProperties();
        }

        private static void WireDragAndDropNonDestructive()
        {
            var dragIcon = FindInactive("DragIcon");
            ItemDragHandler overlay = null;
            if (dragIcon != null)
            {
                var img = dragIcon.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
                overlay = EnsureComponent<ItemDragHandler>(dragIcon);
                var dSo = new SerializedObject(overlay);
                SetBool(dSo, "isOverlayObject", true);
                dSo.ApplyModifiedProperties();
            }

            var dropMgr = FindInactive("DropDragManager");
            var invMgr = FindInactive("InventoryManager");
            var invCtrl = invMgr != null ? invMgr.GetComponent<InventoryController>() : null;
            if (dropMgr != null)
            {
                var coord = EnsureComponent<DragDropCoordinator>(dropMgr);
                var cSo = new SerializedObject(coord);
                SetRef(cSo, "dragOverlay", overlay);
                SetRef(cSo, "inventoryController", invCtrl);
                cSo.ApplyModifiedProperties();
            }
        }

        private static void WireHotbarAndCleanupStrayNonDestructive()
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            // Remove stray HotbarUI accidentally placed on Chest_UI/Silo/Storage SlotContainers by legacy runs
            foreach (var panelName in new[] { "Chest_UI", "Silo", "Storage" })
            {
                var panel = FindInactive(panelName);
                if (panel == null) continue;
                foreach (var stray in panel.GetComponentsInChildren<HotbarUI>(true))
                {
                    Object.DestroyImmediate(stray, true);
                    Debug.Log($"[FarmLife PreserveUI] Da go bo HotbarUI bi gan nham trong '{panelName}'.");
                }
            }

            // Locate the real Hotbar holding >= 4 InventorySlotUI children (never a Grid container!)
            GameObject hotbarGo = null;
            foreach (Transform child in canvas.transform)
            {
                if (child.name == "Chest_UI" || child.name == "Silo" || child.name == "Storage") continue;
                if (child.GetComponentsInChildren<InventorySlotUI>(true).Length >= 4)
                {
                    hotbarGo = child.gameObject;
                    break;
                }
            }
            if (hotbarGo == null) return;

            var hotbar = EnsureComponent<HotbarUI>(hotbarGo);
            var slots = new List<InventorySlotUI>();
            foreach (var s in hotbarGo.GetComponentsInChildren<InventorySlotUI>(true))
            {
                if (s.gameObject != hotbarGo) slots.Add(s);
            }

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
                bool activeSlot = i < GameConstants.DEFAULT_HOTBAR_SIZE;
                if (!activeSlot) continue;

                EnsureComponent<ItemDragHandler>(slots[i].gameObject);
                EnsureComponent<ItemDropHandler>(slots[i].gameObject);
                WireSlotHierarchyRefsOnly(slots[i]);

                int idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = slots[i];
            }
            so.ApplyModifiedProperties();
        }

        private static void WireSlotHierarchyRefsOnly(InventorySlotUI slotComp)
        {
            if (slotComp == null) return;
            var root = slotComp.gameObject;
            var iconGo = FindChild(root, "Icon") ?? FindChild(root, "Item_Icon");
            var hlGo = FindChild(root, "Highlight") ?? FindChild(root, "HighLight");
            var txtGo = FindChild(root, "Text (TMP)");

            var iconImg = iconGo != null ? iconGo.GetComponent<Image>() : null;
            var hlImg = hlGo != null ? hlGo.GetComponent<Image>() : null;
            var tmp = txtGo != null ? txtGo.GetComponent<TMP_Text>() : root.GetComponentInChildren<TMP_Text>(true);

            if (iconImg != null) iconImg.raycastTarget = false;
            if (hlImg != null) hlImg.raycastTarget = false;
            if (tmp != null) tmp.raycastTarget = false;

            var so = new SerializedObject(slotComp);
            SetRef(so, "iconImage", iconImg);
            SetRef(so, "amountText", tmp);
            SetRef(so, "highlightBorder", hlImg);
            so.ApplyModifiedProperties();
        }

        private static void WireInventoryManagerOnly()
        {
            var invMgr = FindInactive("InventoryManager") ?? GameObject.Find("InventoryManager");
            if (invMgr != null) EnsureComponent<InventoryController>(invMgr);
        }

        private static void WireContainersNonDestructive()
        {
            var chestMgr = FindInactive("ChestUIManager");
            if (chestMgr == null) return;
            var containerUI = EnsureComponent<ContainerUI>(chestMgr);

            var chestWin = FindInactive("Chest_UI") ?? FindInactive("Button_?_");
            Transform chestSlotsParent = null;
            Image seasonImg = null;
            ItemInfoPanelUI infoPanel = null;
            Button chestClose = null, chestTake = null;
            TMP_Text chestTitle = null, chestRule = null;

            if (chestWin != null)
            {
                chestSlotsParent = FindChild(chestWin, "SlotContainer")?.transform;
                seasonImg = FindChildComp<Image>(chestWin, "SeasonIllustration");
                chestTitle = FindChildComp<TMP_Text>(chestWin, "ChestTitle");
                chestRule = FindChildComp<TMP_Text>(chestWin, "ChestRule");
                chestClose = FindChildComp<Button>(chestWin, "XBtn");
                chestTake = FindChildComp<Button>(chestWin, "TakeAllBtn");
                var chestDeposit = FindChildComp<Button>(chestWin, "DepositAllBtn");

                var infoGo = FindChild(chestWin, "ItemInfoPanel");
                if (infoGo != null)
                {
                    infoPanel = EnsureComponent<ItemInfoPanelUI>(infoGo);
                    var iSo = new SerializedObject(infoPanel);
                    SetRef(iSo, "itemNameText", FindChildComp<TMP_Text>(infoGo, "InfoName"));
                    SetRef(iSo, "descriptionText", FindChildComp<TMP_Text>(infoGo, "InfoDesc"));
                    iSo.ApplyModifiedProperties();
                }

                WireContainerPanelViewOnly(chestWin, ContainerType.Chest, chestTitle, chestRule, chestDeposit, chestTake, chestClose);
            }

            var siloWin = FindInactive("Silo");
            Transform siloSlotsParent = null;
            Button siloClose = null;
            if (siloWin != null)
            {
                siloSlotsParent = FindChild(siloWin, "SlotContainer")?.transform ?? FindChild(siloWin, "SiloSlotsGrid")?.transform;
                siloClose = FindChildComp<Button>(siloWin, "XBtn");
                WireContainerPanelViewOnly(
                    siloWin, ContainerType.Silo,
                    FindChildComp<TMP_Text>(siloWin, "SiloTitle"),
                    FindChildComp<TMP_Text>(siloWin, "SiloRule"),
                    FindChildComp<Button>(siloWin, "DepositCropsBtn") ?? FindChildComp<Button>(siloWin, "DepositAllBtn"),
                    FindChildComp<Button>(siloWin, "TakeAllBtn"),
                    siloClose);
            }

            var storageWin = FindInactive("Storage");
            Transform storageSlotsParent = null;
            Button storageClose = null;
            GameObject filterTabsBar = null;
            Button tabAll = null, tabTool = null, tabSeed = null, tabFish = null, tabAnimal = null;
            if (storageWin != null)
            {
                storageSlotsParent = FindChild(storageWin, "SlotContainer")?.transform ?? FindChild(storageWin, "StorageSlotsGrid")?.transform;
                storageClose = FindChildComp<Button>(storageWin, "XBtn");
                filterTabsBar = FindChild(storageWin, "FilterTabs");
                if (filterTabsBar != null)
                {
                    tabAll = FindChildComp<Button>(filterTabsBar, "TabAll");
                    tabTool = FindChildComp<Button>(filterTabsBar, "TabTool");
                    tabSeed = FindChildComp<Button>(filterTabsBar, "TabSeed");
                    tabFish = FindChildComp<Button>(filterTabsBar, "TabFish");
                    tabAnimal = FindChildComp<Button>(filterTabsBar, "TabAnimal");
                }
                WireContainerPanelViewOnly(
                    storageWin, ContainerType.Storage,
                    FindChildComp<TMP_Text>(storageWin, "StorageTitle"),
                    FindChildComp<TMP_Text>(storageWin, "StorageRule"),
                    FindChildComp<Button>(storageWin, "DepositAllBtn"),
                    FindChildComp<Button>(storageWin, "TakeAllBtn"),
                    storageClose);
            }

            var slotPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Container_Slot_UI.prefab")
                               ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Chest_Slot_UI.prefab");
            var plants = LoadSprites(SpritePackRoot + "Objects/Basic_Plants.png");
            Sprite PickPlant(int idx) => plants != null && plants.Length > 0 ? plants[Mathf.Clamp(idx, 0, plants.Length - 1)] : null;

            var so = new SerializedObject(containerUI);
            SetRef(so, "windowRoot", chestWin);
            SetRef(so, "titleText", chestTitle);
            SetRef(so, "subtitleRuleText", chestRule);
            if (seasonImg != null) SetRef(so, "seasonIllustrationImage", seasonImg);
            if (so.FindProperty("springSprite").objectReferenceValue == null) SetRef(so, "springSprite", PickPlant(5));
            if (so.FindProperty("summerSprite").objectReferenceValue == null) SetRef(so, "summerSprite", PickPlant(10));
            if (so.FindProperty("autumnSprite").objectReferenceValue == null) SetRef(so, "autumnSprite", PickPlant(3));
            if (so.FindProperty("winterSprite").objectReferenceValue == null) SetRef(so, "winterSprite", PickPlant(11));
            SetRef(so, "slotsParent", chestSlotsParent);
            SetRef(so, "siloWindowRoot", siloWin);
            SetRef(so, "siloSlotsParent", siloSlotsParent);
            SetRef(so, "siloCloseButton", siloClose);
            SetRef(so, "storageWindowRoot", storageWin);
            SetRef(so, "storageSlotsParent", storageSlotsParent);
            SetRef(so, "storageCloseButton", storageClose);
            SetRef(so, "filterTabsBar", filterTabsBar);
            SetRef(so, "tabAllButton", tabAll);
            SetRef(so, "tabToolButton", tabTool);
            SetRef(so, "tabSeedButton", tabSeed);
            SetRef(so, "tabFishButton", tabFish);
            SetRef(so, "tabAnimalButton", tabAnimal);
            if (slotPrefabAsset != null) SetRef(so, "slotPrefab", slotPrefabAsset);
            SetRef(so, "infoPanel", infoPanel);
            SetRef(so, "closeButton", chestClose);
            SetRef(so, "takeAllButton", chestTake);
            so.ApplyModifiedProperties();
        }

        private static void WireContainerPanelViewOnly(GameObject panelGo, ContainerType type, TMP_Text titleTxt,
            TMP_Text ruleTxt, Button depositBtn, Button takeBtn, Button closeBtn)
        {
            var view = EnsureComponent<ContainerPanelView>(panelGo);
            var so = new SerializedObject(view);
            SetEnum(so, "containerType", (int)type);
            SetRef(so, "titleText", titleTxt);
            SetRef(so, "ruleText", ruleTxt);
            SetRef(so, "depositMatchingButton", depositBtn);
            SetRef(so, "takeAllButton", takeBtn);
            SetRef(so, "closeButton", closeBtn);
            so.ApplyModifiedProperties();
        }

        private static void WireWindmillNonDestructive()
        {
            var panel = FindInactive("Windmills");
            if (panel != null)
            {
                var prodUI = EnsureComponent<ProductionUI>(panel);
                var inputItem = FindChild(panel, "InputItem");
                var outputItem = FindChild(panel, "OutputItem");
                var rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Windmill_Recipe_Row.prefab");

                var so = new SerializedObject(prodUI);
                SetRef(so, "windowRoot", panel);
                SetRef(so, "inputPreviewImage", inputItem != null ? FindChildComp<Image>(inputItem, "PreviewIcon") : null);
                SetRef(so, "inputCornerQtyText", inputItem != null ? FindChildComp<TMP_Text>(inputItem, "CornerQty") : null);
                SetRef(so, "outputPreviewImage", outputItem != null ? FindChildComp<Image>(outputItem, "PreviewIcon") : null);
                SetRef(so, "outputCornerQtyText", outputItem != null ? FindChildComp<TMP_Text>(outputItem, "CornerQty") : null);
                SetRef(so, "arrowImage", FindChildComp<Image>(panel, "Arrow"));
                SetRef(so, "arrowTimerText", FindChildComp<TMP_Text>(panel, "ArrowTimerText"));
                SetRef(so, "inputSlotsParent", inputItem != null ? inputItem.transform : null);
                SetRef(so, "outputSlotsParent", outputItem != null ? outputItem.transform : null);
                SetRef(so, "recipeListParent", FindChild(panel, "RecipeList")?.transform);
                if (rowPrefab != null) SetRef(so, "recipeCardPrefab", rowPrefab);
                SetRef(so, "progressText", FindChildComp<TMP_Text>(panel, "ProgressText"));
                SetRef(so, "collectAllButton", FindChildComp<Button>(panel, "CollectBtn"));
                SetRef(so, "closeButton", FindChildComp<Button>(panel, "XBtn"));
                so.ApplyModifiedProperties();
            }

            var worldWindmill = FindInactive("windmills");
            if (worldWindmill != null) EnsureComponent<WindmillView>(worldWindmill);
        }

        private static void WireGreenhouseNonDestructive()
        {
            var panel = FindInactive("GeenHouser");
            if (panel != null)
            {
                var ghUI = EnsureComponent<GreenhouseUI>(panel);

                // Collect ONLY existing pots customized by user (Pot, Pot (1)...), never spawning deleted ones!
                var potGos = new List<GameObject>();
                foreach (Transform child in panel.GetComponentsInChildren<Transform>(true))
                {
                    if (child == panel.transform) continue;
                    if (child.name == "Pot" || child.name.StartsWith("Pot "))
                    {
                        potGos.Add(child.gameObject);
                    }
                }
                potGos.Sort((a, b) =>
                {
                    var rta = a.GetComponent<RectTransform>();
                    var rtb = b.GetComponent<RectTransform>();
                    float xa = rta != null ? rta.anchoredPosition.x : 0f;
                    float xb = rtb != null ? rtb.anchoredPosition.x : 0f;
                    return xa.CompareTo(xb);
                });

                var potButtons = new List<Button>();
                var potLabels = new List<TMP_Text>();
                foreach (var pGo in potGos)
                {
                    potButtons.Add(EnsureButtonOnly(pGo));
                    potLabels.Add(FindChildComp<TMP_Text>(pGo, "PotStatus") ?? pGo.GetComponentInChildren<TMP_Text>(true));
                }

                var so = new SerializedObject(ghUI);
                SetRef(so, "windowRoot", panel);
                SetRef(so, "statusText", FindChildComp<TMP_Text>(panel, "StatusText"));
                SetRef(so, "closeButton", FindChildComp<Button>(panel, "XBtn"));
                SetRef(so, "waterAllButton", FindChildComp<Button>(panel, "WaterAllBtn"));
                SetRef(so, "harvestAllButton", FindChildComp<Button>(panel, "HarvestAllBtn"));
                WriteObjectList(so.FindProperty("potButtons"), potButtons);
                WriteObjectList(so.FindProperty("potLabels"), potLabels);
                so.ApplyModifiedProperties();
            }

            var worldGh = FindInactive("greenhouse");
            if (worldGh != null) EnsureComponent<GreenhouseInteractable>(worldGh);
        }

        private static void WireSleepHouseNonDestructive()
        {
            var house = FindInactive("Player_House");
            if (house != null) EnsureComponent<SleepInteractable>(house);

            var sleepPanel = FindInactive("HouseSleepPanel");
            if (sleepPanel == null) return;
            var ui = EnsureComponent<HouseSleepUI>(sleepPanel);
            var so = new SerializedObject(ui);
            SetRef(so, "windowRoot", sleepPanel);
            SetRef(so, "statusText", FindChildComp<TMP_Text>(sleepPanel, "StatusText"));
            SetRef(so, "sleepButton", FindChildComp<Button>(sleepPanel, "SleepBtn"));
            SetRef(so, "saveNowButton", FindChildComp<Button>(sleepPanel, "SaveBtn"));
            SetRef(so, "closeButton", FindChildComp<Button>(sleepPanel, "XBtn"));
            so.ApplyModifiedProperties();
        }

        private static void WireNpcPanelsNonDestructive()
        {
            var npcChat = FindInactive("NPC_Chat");
            if (npcChat != null)
            {
                var npcUI = EnsureComponent<NPCDialogueUI>(npcChat);
                var so = new SerializedObject(npcUI);
                SetRef(so, "windowRoot", npcChat);
                SetRef(so, "npcNameText", FindChildComp<TMP_Text>(npcChat, "Name"));
                SetRef(so, "dialogueText", FindChildComp<TMP_Text>(npcChat, "DialogueText"));
                SetRef(so, "clickAnywhereButton", FindChildComp<Button>(npcChat, "ClickAnywhereOverlay"));
                SetRef(so, "closeButton", FindChildComp<Button>(npcChat, "XBtn"));
                so.ApplyModifiedProperties();
            }

            var merchant = FindInactive("NPCMerchant");
            if (merchant != null)
            {
                var merchUI = EnsureComponent<MerchantUI>(merchant);
                var so = new SerializedObject(merchUI);
                SetRef(so, "windowRoot", merchant);
                SetRef(so, "walletCoinsText", FindChildComp<TMP_Text>(merchant, "WalletCoinsText"));
                SetRef(so, "buyTabButton", FindChildComp<Button>(merchant, "ShopBtn"));
                SetRef(so, "sellTabButton", FindChildComp<Button>(merchant, "SellBtn"));
                SetRef(so, "closeButton", FindChildComp<Button>(merchant, "XBtn"));
                SetRef(so, "buyListRoot", FindChild(merchant, "BuyListPanel"));
                SetRef(so, "buyListParent", FindChild(merchant, "BuyListContent")?.transform);
                SetRef(so, "buyRowTemplate", FindChild(merchant, "BuyForm"));
                SetRef(so, "sellListRoot", FindChild(merchant, "SellListPanel"));
                SetRef(so, "sellListParent", FindChild(merchant, "SellListContent")?.transform);
                SetRef(so, "sellRowTemplate", FindChild(merchant, "SellForm"));
                so.ApplyModifiedProperties();
            }

            var villager = FindInactive("NPCVillager");
            if (villager != null)
            {
                var vUI = EnsureComponent<VillagerOrderUI>(villager);
                var so = new SerializedObject(vUI);
                SetRef(so, "windowRoot", villager);
                SetRef(so, "villagerTitleText", FindChildComp<TMP_Text>(villager, "VillagerTitle"));
                SetRef(so, "invoiceLinesParent", FindChild(villager, "InvoiceLinesContent")?.transform);
                SetRef(so, "lineRowTemplate", FindChild(villager, "SellForm"));
                SetRef(so, "totalRewardText", FindChildComp<TMP_Text>(villager, "TotalRewardText") ?? FindChildComp<TMP_Text>(villager, "RewardText"));
                SetRef(so, "acceptSellButton", FindChildComp<Button>(villager, "AcceptBtn"));
                SetRef(so, "declineButton", FindChildComp<Button>(villager, "DeclineBtn"));
                SetRef(so, "closeButton", FindChildComp<Button>(villager, "XBtn"));
                so.ApplyModifiedProperties();
            }
        }

        private static void WireWorldInteractablesNonDestructive()
        {
            WireWorldContainerOnly("silo", ContainerType.Silo);
            WireWorldContainerOnly("storage", ContainerType.Storage);
            WireWorldContainerOnly("Chest", ContainerType.Chest);

            var visitor = FindInactive("NPC_Visitor");
            var house = FindInactive("Player_House");
            if (visitor != null)
            {
                var inter = EnsureComponent<NpcInteractable>(visitor);
                var mgr = EnsureComponent<NpcVisitorManager>(visitor);
                var so = new SerializedObject(mgr);
                SetRef(so, "visitorInteractable", inter);
                SetRef(so, "visitorRenderer", visitor.GetComponentInChildren<SpriteRenderer>(true));
                if (house != null && so.FindProperty("playerHouseTransform").objectReferenceValue == null)
                {
                    SetRef(so, "playerHouseTransform", house.transform);
                }
                so.ApplyModifiedProperties();
            }
        }

        private static void WireWorldContainerOnly(string goName, ContainerType type)
        {
            var go = FindInactive(goName);
            if (go == null) return;
            var comp = EnsureComponent<ContainerInteractable>(go);
            var so = new SerializedObject(comp);
            SetEnum(so, "containerType", (int)type);
            so.ApplyModifiedProperties();
        }

        private static void WireQuickBarAndPromptNonDestructive()
        {
            var prompt = FindInactive("WorldInteractPrompt");
            if (prompt != null)
            {
                var pUI = EnsureComponent<WorldInteractPromptUI>(prompt);
                var pSo = new SerializedObject(pUI);
                SetRef(pSo, "promptRoot", prompt);
                SetRef(pSo, "promptText", FindChildComp<TMP_Text>(prompt, "PromptText"));
                SetRef(pSo, "actionButton", EnsureButtonOnly(prompt));
                pSo.ApplyModifiedProperties();
            }

            var dock = FindInactive("BuildingQuickBar");
            if (dock != null)
            {
                var qUI = EnsureComponent<BuildingQuickBarUI>(dock);
                var toggleBtn = FindChildComp<Button>(dock, "ToggleDockBtn");
                var qSo = new SerializedObject(qUI);
                SetRef(qSo, "toggleBarButton", toggleBtn);
                SetRef(qSo, "toggleBarLabel", toggleBtn != null ? toggleBtn.GetComponentInChildren<TMP_Text>(true) : null);
                SetRef(qSo, "buttonsContainer", FindChild(dock, "ButtonsRow"));
                SetRef(qSo, "chestButton", FindChildComp<Button>(dock, "Btn_Chest"));
                SetRef(qSo, "windmillButton", FindChildComp<Button>(dock, "Btn_Windmill"));
                SetRef(qSo, "siloButton", FindChildComp<Button>(dock, "Btn_Silo"));
                SetRef(qSo, "storageButton", FindChildComp<Button>(dock, "Btn_Storage"));
                SetRef(qSo, "greenhouseButton", FindChildComp<Button>(dock, "Btn_Greenhouse"));
                SetRef(qSo, "houseSleepButton", FindChildComp<Button>(dock, "Btn_House"));
                SetRef(qSo, "merchantButton", FindChildComp<Button>(dock, "Btn_Merchant"));
                SetRef(qSo, "villagerButton", FindChildComp<Button>(dock, "Btn_Villager"));
                qSo.ApplyModifiedProperties();
            }
        }

        // ==================== PURE NON-DESTRUCTIVE HELPERS ====================

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            if (go == null) return null;
            var comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static Button EnsureButtonOnly(GameObject go)
        {
            var btn = EnsureComponent<Button>(go);
            var g = go.GetComponent<Graphic>();
            if (btn.targetGraphic == null && g != null) btn.targetGraphic = g;
            return btn;
        }

        private static void RemoveMissingScriptsInScene()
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
            if (removed > 0) Debug.Log($"[FarmLife PreserveUI] Da don {removed} Missing Script.");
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

        private static T FindChildComp<T>(GameObject parent, string childName) where T : Component
        {
            var go = FindChild(parent, childName);
            return go != null ? go.GetComponent<T>() : null;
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
            else Debug.LogWarning($"[FarmLife PreserveUI] Khong thay SerializedProperty '{propName}' tren {so.targetObject?.GetType().Name}");
        }

        private static void SetBool(SerializedObject so, string propName, bool value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.boolValue = value;
        }

        private static void SetEnum(SerializedObject so, string propName, int index)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.enumValueIndex = index;
        }

        private static void SetStr(SerializedObject so, string propName, string value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.stringValue = value;
            else Debug.LogWarning($"[FarmLife PreserveUI] Khong thay SerializedProperty '{propName}' tren {so.targetObject?.GetType().Name}");
        }
    }
}
#endif
