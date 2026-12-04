using FreelancerSim.Data;
using FreelancerSim.Interaction;
using FreelancerSim.Interaction.Interactables;
using FreelancerSim.Player;
using FreelancerSim.Systems;
using FreelancerSim.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FreelancerSim.Editor
{
    /// <summary>
    /// Tool Editor 1-klik untuk membangun scene greybox Fase 1 di Assets/_Project/Scenes/Dev_Programmer/
    /// lengkap dengan GameTimeManager, PlayerStatsManager, YoFoodDeliveryService, FPP Mobile Controller,
    /// 5 titik interaksi kamar kos, HUD status (Hari/Jam/Energy/Mood/Uang/Tagihan 14 hari), dan modal Laptop/HP placeholder.
    /// </summary>
    public static class Sprint1GreyboxSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Dev_Programmer/Dev_KosGreybox.unity";
        private const string MovementConfigAssetPath = "Assets/_Project/ScriptableObjects/Config/PlayerMovementConfig.asset";
        private const string BalanceConfigAssetPath = "Assets/_Project/ScriptableObjects/Config/GameBalanceConfig.asset";
        private const string GreyboxMatFolder = "Assets/_Project/Prefabs/Greybox/Materials";

        [MenuItem("FreelancerSim/Fase 1/Build Greybox Test Scene")]
        public static void BuildGreyboxTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            PlayerMovementConfigSO movementConfig = GetOrCreateAsset<PlayerMovementConfigSO>(MovementConfigAssetPath);
            GameBalanceConfigSO balanceConfig = GetOrCreateAsset<GameBalanceConfigSO>(BalanceConfigAssetPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            BuildGreyboxRoom();

            (GameTimeManager timeManager, PlayerStatsManager statsManager, YoFoodDeliveryService yoFoodService, PhoneHudInteractable phoneHud) =
                BuildCoreSystems(balanceConfig);

            LaptopInteractable laptop = BuildInteractableProps(timeManager, statsManager, yoFoodService);

            (FirstPersonController playerController, PlayerInteractor interactor, MobileInputRouter inputRouter) =
                BuildPlayerRig(movementConfig);

            phoneHud.Configure(timeManager, playerController, interactor);

            BuildMobileHud(
                timeManager,
                statsManager,
                yoFoodService,
                laptop,
                phoneHud,
                interactor,
                inputRouter);

            BuildEventSystem();

            AssetDatabase.SaveAssets();
            EnsureParentFolderExists(ScenePath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Sprint1GreyboxSceneBuilder] Scene greybox Fase 1 berhasil dibuat di '{ScenePath}'. " +
                "Tekan Play untuk mencoba FPP Mobile, 5 titik interaksi (Laptop, HP HUD, Pintu Kos + YoFood, Kasur, Sudut Santai), " +
                "GameTimeManager (pause saat buka Laptop/HP), dan PlayerStatsManager (Energy/Mood/Uang/Tagihan 14 hari).");
        }

        private static T GetOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureParentFolderExists(assetPath);
            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, assetPath);
            AssetDatabase.SaveAssets();
            return instance;
        }

        private static (GameTimeManager, PlayerStatsManager, YoFoodDeliveryService, PhoneHudInteractable) BuildCoreSystems(
            GameBalanceConfigSO balanceConfig)
        {
            GameObject systemsRoot = new GameObject("--- Game Systems ---");

            GameTimeManager timeManager = systemsRoot.AddComponent<GameTimeManager>();
            timeManager.Configure(balanceConfig);

            PlayerStatsManager statsManager = systemsRoot.AddComponent<PlayerStatsManager>();
            statsManager.Configure(balanceConfig, timeManager);

            YoFoodDeliveryService yoFoodService = systemsRoot.AddComponent<YoFoodDeliveryService>();
            yoFoodService.Configure(balanceConfig, timeManager, statsManager);

            PhoneHudInteractable phoneHud = systemsRoot.AddComponent<PhoneHudInteractable>();

            return (timeManager, statsManager, yoFoodService, phoneHud);
        }

        private static void BuildLighting()
        {
            GameObject lightingRoot = new GameObject("--- Lighting ---");

            GameObject sunGo = new GameObject("Directional Light (Warm Window)");
            sunGo.transform.SetParent(lightingRoot.transform);
            sunGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            GameObject lampGo = new GameObject("Room Ceiling Light");
            lampGo.transform.SetParent(lightingRoot.transform);
            lampGo.transform.position = new Vector3(0f, 2.55f, 0f);
            Light lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.88f, 0.72f);
            lamp.intensity = 4f;
            lamp.range = 8f;
        }

        private static void BuildGreyboxRoom()
        {
            GameObject roomRoot = new GameObject("--- Greybox Kamar Kos (4m x 5m) ---");

            Material floorMat = GetOrCreateUrpMaterial("Greybox_Floor", new Color(0.58f, 0.45f, 0.33f));
            Material wallMat = GetOrCreateUrpMaterial("Greybox_Wall", new Color(0.92f, 0.89f, 0.82f));
            Material ceilingMat = GetOrCreateUrpMaterial("Greybox_Ceiling", new Color(0.96f, 0.96f, 0.95f));
            Material deskMat = GetOrCreateUrpMaterial("Greybox_Desk", new Color(0.45f, 0.30f, 0.18f));

            CreateBox("Floor", roomRoot.transform, new Vector3(0f, -0.05f, 0f), new Vector3(4.2f, 0.1f, 5.2f), floorMat);
            CreateBox("Ceiling", roomRoot.transform, new Vector3(0f, 2.85f, 0f), new Vector3(4.2f, 0.1f, 5.2f), ceilingMat);

            CreateBox("Wall_North", roomRoot.transform, new Vector3(0f, 1.4f, 2.55f), new Vector3(4.2f, 2.8f, 0.1f), wallMat);
            CreateBox("Wall_South", roomRoot.transform, new Vector3(0f, 1.4f, -2.55f), new Vector3(4.2f, 2.8f, 0.1f), wallMat);
            CreateBox("Wall_East", roomRoot.transform, new Vector3(2.05f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 5.2f), wallMat);
            CreateBox("Wall_West", roomRoot.transform, new Vector3(-2.05f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 5.2f), wallMat);

            CreateBox("Greybox_MejaKerja", roomRoot.transform, new Vector3(0f, 0.38f, 1.95f), new Vector3(1.4f, 0.76f, 0.7f), deskMat);
        }

        private static LaptopInteractable BuildInteractableProps(
            GameTimeManager timeManager,
            PlayerStatsManager statsManager,
            YoFoodDeliveryService yoFoodService)
        {
            GameObject propsRoot = new GameObject("--- Interactable Props (Root Logic + Child Visual) ---");

            // Titik 1: MEJA / LAPTOP
            GameObject laptopRoot = new GameObject("Prop_Laptop");
            laptopRoot.transform.SetParent(propsRoot.transform);
            laptopRoot.transform.position = new Vector3(0f, 0.78f, 1.92f);
            BoxCollider laptopCol = laptopRoot.AddComponent<BoxCollider>();
            laptopCol.size = new Vector3(0.50f, 0.32f, 0.40f);
            laptopCol.center = new Vector3(0f, 0.14f, 0f);
            LaptopInteractable laptop = laptopRoot.AddComponent<LaptopInteractable>();
            laptop.Configure(timeManager);

            GameObject laptopVisual = new GameObject("Visual");
            laptopVisual.transform.SetParent(laptopRoot.transform, false);
            Material laptopBodyMat = GetOrCreateUrpMaterial("Greybox_LaptopBody", new Color(0.18f, 0.20f, 0.24f));
            Material laptopScreenMat = GetOrCreateUrpMaterial("Greybox_LaptopScreen", new Color(0.22f, 0.56f, 0.88f));
            CreateBox("Base", laptopVisual.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.38f, 0.03f, 0.26f), laptopBodyMat, withCollider: false);
            GameObject screen = CreateBox("Screen", laptopVisual.transform, new Vector3(0f, 0.14f, 0.13f), new Vector3(0.38f, 0.24f, 0.02f), laptopScreenMat, withCollider: false);
            screen.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            // Titik 3: PINTU KOS (terhubung ke YoFoodDeliveryService)
            GameObject doorRoot = new GameObject("Prop_PintuKos");
            doorRoot.transform.SetParent(propsRoot.transform);
            doorRoot.transform.position = new Vector3(0.85f, 0f, -2.46f);
            BoxCollider doorCol = doorRoot.AddComponent<BoxCollider>();
            doorCol.size = new Vector3(0.95f, 2.1f, 0.16f);
            doorCol.center = new Vector3(0f, 1.05f, 0f);
            KosDoorInteractable doorInteractable = doorRoot.AddComponent<KosDoorInteractable>();
            doorInteractable.ConfigureYoFoodService(yoFoodService);

            GameObject doorPivot = new GameObject("DoorPivot");
            doorPivot.transform.SetParent(doorRoot.transform, false);
            doorPivot.transform.localPosition = new Vector3(-0.45f, 0f, 0f);
            doorInteractable.ConfigureDoorPivot(doorPivot.transform);

            Material doorMat = GetOrCreateUrpMaterial("Greybox_Door", new Color(0.42f, 0.25f, 0.14f));
            Material handleMat = GetOrCreateUrpMaterial("Greybox_Handle", new Color(0.85f, 0.72f, 0.25f));
            CreateBox("Visual_DoorLeaf", doorPivot.transform, new Vector3(0.45f, 1.05f, 0f), new Vector3(0.9f, 2.1f, 0.06f), doorMat, withCollider: false);
            CreateBox("Visual_Handle", doorPivot.transform, new Vector3(0.80f, 1.0f, 0.05f), new Vector3(0.10f, 0.04f, 0.06f), handleMat, withCollider: false);

            // Titik 4: KASUR
            GameObject bedRoot = new GameObject("Prop_Kasur");
            bedRoot.transform.SetParent(propsRoot.transform);
            bedRoot.transform.position = new Vector3(-1.32f, 0f, 0.35f);
            BoxCollider bedCol = bedRoot.AddComponent<BoxCollider>();
            bedCol.size = new Vector3(1.15f, 0.55f, 2.05f);
            bedCol.center = new Vector3(0f, 0.275f, 0f);
            BedInteractable bedInteractable = bedRoot.AddComponent<BedInteractable>();
            bedInteractable.Configure(timeManager, statsManager);

            GameObject bedVisual = new GameObject("Visual");
            bedVisual.transform.SetParent(bedRoot.transform, false);
            Material mattressMat = GetOrCreateUrpMaterial("Greybox_Mattress", new Color(0.24f, 0.44f, 0.62f));
            Material pillowMat = GetOrCreateUrpMaterial("Greybox_Pillow", new Color(0.95f, 0.95f, 0.92f));
            CreateBox("Mattress", bedVisual.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.1f, 0.44f, 2.0f), mattressMat, withCollider: false);
            CreateBox("Pillow", bedVisual.transform, new Vector3(0f, 0.49f, 0.72f), new Vector3(0.65f, 0.12f, 0.36f), pillowMat, withCollider: false);

            // Titik 5: PROPERTI TAMBAHAN (Sudut Santai: Dispenser Galon & Cermin)
            GameObject prop5Root = new GameObject("Prop_SudutSantai");
            prop5Root.transform.SetParent(propsRoot.transform);
            prop5Root.transform.position = new Vector3(1.55f, 0f, 0.55f);
            BoxCollider prop5Col = prop5Root.AddComponent<BoxCollider>();
            prop5Col.size = new Vector3(0.55f, 1.35f, 0.55f);
            prop5Col.center = new Vector3(0f, 0.675f, 0f);
            RoomPropInteractable roomProp = prop5Root.AddComponent<RoomPropInteractable>();
            roomProp.Configure(timeManager, statsManager);

            GameObject prop5Visual = new GameObject("Visual");
            prop5Visual.transform.SetParent(prop5Root.transform, false);
            Material dispenserMat = GetOrCreateUrpMaterial("Greybox_Dispenser", new Color(0.88f, 0.90f, 0.93f));
            Material gallonMat = GetOrCreateUrpMaterial("Greybox_Gallon", new Color(0.35f, 0.72f, 0.92f));
            CreateBox("DispenserBody", prop5Visual.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.90f, 0.38f), dispenserMat, withCollider: false);
            CreateBox("WaterGallon", prop5Visual.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.28f, 0.36f, 0.28f), gallonMat, withCollider: false);

            return laptop;
        }

        private static (FirstPersonController, PlayerInteractor, MobileInputRouter) BuildPlayerRig(
            PlayerMovementConfigSO movementConfig)
        {
            GameObject playerGo = new GameObject("PlayerRig");
            playerGo.transform.position = new Vector3(0.30f, 0.05f, -0.35f);

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.minMoveDistance = 0.001f;

            MobileInputRouter inputRouter = playerGo.AddComponent<MobileInputRouter>();
            FirstPersonController fpp = playerGo.AddComponent<FirstPersonController>();
            PlayerInteractor interactor = playerGo.AddComponent<PlayerInteractor>();

            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(playerGo.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.08f;
            cameraGo.AddComponent<AudioListener>();

            fpp.Configure(cameraGo.transform, inputRouter, movementConfig);
            interactor.Configure(cam, fpp, inputRouter);

            return (fpp, interactor, inputRouter);
        }

        private static void BuildMobileHud(
            GameTimeManager timeManager,
            PlayerStatsManager statsManager,
            YoFoodDeliveryService yoFoodService,
            LaptopInteractable laptop,
            PhoneHudInteractable phoneHud,
            PlayerInteractor interactor,
            MobileInputRouter inputRouter)
        {
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null)
            {
                defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            GameObject canvasGo = new GameObject("MobileHUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            InteractionHUDController hudController = canvasGo.AddComponent<InteractionHUDController>();
            GameHudStatusController statusHud = canvasGo.AddComponent<GameHudStatusController>();
            DeviceOverlayPlaceholderController deviceOverlays = canvasGo.AddComponent<DeviceOverlayPlaceholderController>();

            // 1. TouchLookArea (sisi kanan layar, paling belakang)
            GameObject lookAreaGo = CreateUiObject("TouchLookArea", canvasGo.transform);
            RectTransform lookRect = lookAreaGo.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(0.45f, 0f);
            lookRect.anchorMax = new Vector2(1f, 1f);
            lookRect.offsetMin = Vector2.zero;
            lookRect.offsetMax = Vector2.zero;
            Image lookImg = lookAreaGo.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.005f);
            TouchLookArea touchLookArea = lookAreaGo.AddComponent<TouchLookArea>();

            // 2. VirtualJoystick (kiri bawah)
            GameObject joyContainerGo = CreateUiObject("VirtualJoystick_Area", canvasGo.transform);
            RectTransform joyContainerRect = joyContainerGo.GetComponent<RectTransform>();
            joyContainerRect.anchorMin = new Vector2(0f, 0f);
            joyContainerRect.anchorMax = new Vector2(0.42f, 0.55f);
            joyContainerRect.offsetMin = Vector2.zero;
            joyContainerRect.offsetMax = Vector2.zero;
            Image joyAreaImg = joyContainerGo.AddComponent<Image>();
            joyAreaImg.color = new Color(0f, 0f, 0f, 0.005f);
            VirtualJoystick joystick = joyContainerGo.AddComponent<VirtualJoystick>();

            GameObject joyBgGo = CreateUiObject("Joystick_Background", joyContainerGo.transform);
            RectTransform joyBgRect = joyBgGo.GetComponent<RectTransform>();
            joyBgRect.anchorMin = new Vector2(0f, 0f);
            joyBgRect.anchorMax = new Vector2(0f, 0f);
            joyBgRect.pivot = new Vector2(0.5f, 0.5f);
            joyBgRect.anchoredPosition = new Vector2(210f, 210f);
            joyBgRect.sizeDelta = new Vector2(240f, 240f);
            Image joyBgImg = joyBgGo.AddComponent<Image>();
            joyBgImg.color = new Color(1f, 1f, 1f, 0.22f);
            joyBgImg.raycastTarget = false;

            GameObject joyHandleGo = CreateUiObject("Joystick_Handle", joyBgGo.transform);
            RectTransform joyHandleRect = joyHandleGo.GetComponent<RectTransform>();
            joyHandleRect.anchorMin = new Vector2(0.5f, 0.5f);
            joyHandleRect.anchorMax = new Vector2(0.5f, 0.5f);
            joyHandleRect.pivot = new Vector2(0.5f, 0.5f);
            joyHandleRect.anchoredPosition = Vector2.zero;
            joyHandleRect.sizeDelta = new Vector2(100f, 100f);
            Image joyHandleImg = joyHandleGo.AddComponent<Image>();
            joyHandleImg.color = new Color(1f, 1f, 1f, 0.72f);
            joyHandleImg.raycastTarget = false;

            joystick.ConfigureReferences(joyBgRect, joyHandleRect);
            inputRouter.BindMobileControls(joystick, touchLookArea);

            // 3. Crosshair Tengah
            GameObject crosshairGo = CreateUiObject("Crosshair", canvasGo.transform);
            RectTransform crossRect = crosshairGo.GetComponent<RectTransform>();
            crossRect.anchorMin = new Vector2(0.5f, 0.5f);
            crossRect.anchorMax = new Vector2(0.5f, 0.5f);
            crossRect.sizeDelta = new Vector2(14f, 14f);
            Image crosshairImg = crosshairGo.AddComponent<Image>();
            crosshairImg.color = new Color(1f, 1f, 1f, 0.7f);
            crosshairImg.raycastTarget = false;

            // 4. Top-Left HUD: Hari, Jam, & Countdown Tagihan Kos 14 Hari
            GameObject topLeftPanel = CreatePanel(
                "HUD_DayRentPanel",
                canvasGo.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(30f, -30f),
                new Vector2(480f, 120f),
                new Color(0.08f, 0.10f, 0.14f, 0.78f));

            Text dayTimeText = CreateLabel(
                "DayTimeText",
                topLeftPanel.transform,
                defaultFont,
                28,
                TextAnchor.MiddleLeft,
                Color.white,
                new Vector2(18f, 58f),
                new Vector2(-18f, -10f));

            Text rentText = CreateLabel(
                "RentText",
                topLeftPanel.transform,
                defaultFont,
                21,
                TextAnchor.MiddleLeft,
                new Color(1f, 0.85f, 0.45f),
                new Vector2(18f, 10f),
                new Vector2(-18f, -62f));

            // 5. Top-Right HUD: Energy, Mood, Uang & Tombol HP HUD (Titik Interaksi 2)
            GameObject topRightPanel = CreatePanel(
                "HUD_StatsPanel",
                canvasGo.transform,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-30f, -30f),
                new Vector2(430f, 175f),
                new Color(0.08f, 0.10f, 0.14f, 0.78f));

            Text moneyText = CreateLabel(
                "MoneyText",
                topRightPanel.transform,
                defaultFont,
                26,
                TextAnchor.MiddleRight,
                new Color(0.45f, 0.95f, 0.58f),
                new Vector2(16f, 120f),
                new Vector2(-16f, -10f));

            (Slider energySlider, Text energyText) = CreateStatBar(
                "EnergyBar",
                topRightPanel.transform,
                defaultFont,
                new Vector2(16f, 70f),
                new Vector2(-16f, -68f),
                new Color(0.20f, 0.72f, 0.92f));

            (Slider moodSlider, Text moodText) = CreateStatBar(
                "MoodBar",
                topRightPanel.transform,
                defaultFont,
                new Vector2(16f, 20f),
                new Vector2(-16f, -118f),
                new Color(0.95f, 0.68f, 0.22f));

            Button openPhoneButton = CreateActionButton(
                "PhoneHudButton",
                canvasGo.transform,
                defaultFont,
                "HP (YoFood / Tagihan)",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-30f, -220f),
                new Vector2(280f, 70f),
                new Color(0.18f, 0.44f, 0.82f, 0.94f),
                22);

            // 6. Tombol Interact (kanan bawah)
            Button interactButton = CreateActionButton(
                "InteractButton",
                canvasGo.transform,
                defaultFont,
                "INTERACT",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-110f, 130f),
                new Vector2(300f, 115f),
                new Color(0.15f, 0.58f, 0.36f, 0.92f),
                24);
            Text interactLabel = interactButton.GetComponentInChildren<Text>();

            // 7. Feedback Toast Banner (atas tengah)
            GameObject toastGo = CreatePanel(
                "FeedbackToast",
                canvasGo.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -170f),
                new Vector2(880f, 78f),
                new Color(0.08f, 0.09f, 0.12f, 0.88f));

            Text toastLabel = CreateLabel(
                "ToastText",
                toastGo.transform,
                defaultFont,
                24,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.96f, 0.85f),
                new Vector2(20f, 8f),
                new Vector2(-20f, -8f));

            // 8. Placeholder Modal Laptop (Pause waktu & FPP saat terbuka)
            GameObject laptopModal = CreatePanel(
                "Modal_LaptopPlaceholder",
                canvasGo.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(960f, 560f),
                new Color(0.09f, 0.12f, 0.18f, 0.96f),
                blockRaycasts: true);

            Text laptopTitle = CreateLabel(
                "LaptopContent",
                laptopModal.transform,
                defaultFont,
                26,
                TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(40f, 120f),
                new Vector2(-40f, -40f));
            laptopTitle.text =
                "LAPTOP FREELANCER (Placeholder Fase 1)\n\n" +
                "Waktu game saat ini otomatis PAUSED.\n" +
                "Fase 2 akan menghubungkan: CV Score (0-100), 3 Bidang Lowongan Kerja,\n" +
                "Interview 3 Tier + AI Assistant, dan Project / Side Mission.";

            Button closeLaptopBtn = CreateActionButton(
                "CloseLaptopButton",
                laptopModal.transform,
                defaultFont,
                "Tutup Laptop",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 36f),
                new Vector2(260f, 74f),
                new Color(0.76f, 0.25f, 0.25f, 0.96f),
                24);

            // 9. Placeholder Modal HP (Pause waktu + Pesan YoFood + Bayar Tagihan Kos)
            GameObject phoneModal = CreatePanel(
                "Modal_PhonePlaceholder",
                canvasGo.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(560f, 620f),
                new Color(0.10f, 0.13f, 0.20f, 0.96f),
                blockRaycasts: true);

            Text phoneStatusText = CreateLabel(
                "PhoneStatusText",
                phoneModal.transform,
                defaultFont,
                23,
                TextAnchor.MiddleCenter,
                Color.white,
                new Vector2(30f, 300f),
                new Vector2(-30f, -30f));

            Button orderYoFoodBtn = CreateActionButton(
                "OrderYoFoodButton",
                phoneModal.transform,
                defaultFont,
                "Pesan YoFood (Rp 25.000)",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 210f),
                new Vector2(420f, 74f),
                new Color(0.18f, 0.62f, 0.36f, 0.96f),
                23);

            Button payRentBtn = CreateActionButton(
                "PayRentButton",
                phoneModal.transform,
                defaultFont,
                "Bayar Tagihan Kos",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 120f),
                new Vector2(420f, 74f),
                new Color(0.84f, 0.54f, 0.16f, 0.96f),
                23);

            Button closePhoneBtn = CreateActionButton(
                "ClosePhoneButton",
                phoneModal.transform,
                defaultFont,
                "Tutup HP",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 30f),
                new Vector2(260f, 70f),
                new Color(0.76f, 0.25f, 0.25f, 0.96f),
                23);

            hudController.Configure(
                interactor,
                inputRouter,
                interactButton,
                interactButton.gameObject,
                interactLabel,
                crosshairImg,
                toastGo,
                toastLabel);

            statusHud.ConfigureLegacyGreybox(
                timeManager,
                statsManager,
                yoFoodService,
                hudController,
                dayTimeText,
                rentText,
                moneyText,
                energySlider,
                energyText,
                moodSlider,
                moodText);

            deviceOverlays.Configure(
                laptop,
                phoneHud,
                yoFoodService,
                statsManager,
                hudController,
                openPhoneButton,
                laptopModal,
                closeLaptopBtn,
                phoneModal,
                closePhoneBtn,
                orderYoFoodBtn,
                payRentBtn,
                phoneStatusText);
        }

        private static void BuildEventSystem()
        {
            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color color,
            bool blockRaycasts = false)
        {
            GameObject panelGo = CreateUiObject(name, parent);
            RectTransform rect = panelGo.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            Image img = panelGo.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = blockRaycasts;
            return panelGo;
        }

        private static Text CreateLabel(
            string name,
            Transform parent,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Color color,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject go = CreateUiObject(name, parent);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            Text label = go.AddComponent<Text>();
            label.font = font;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private static Button CreateActionButton(
            string name,
            Transform parent,
            Font font,
            string labelText,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color bgColor,
            int fontSize)
        {
            GameObject btnGo = CreateUiObject(name, parent);
            RectTransform rect = btnGo.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;

            Image img = btnGo.AddComponent<Image>();
            img.color = bgColor;
            Button button = btnGo.AddComponent<Button>();
            button.targetGraphic = img;

            Text label = CreateLabel("Label", btnGo.transform, font, fontSize, TextAnchor.MiddleCenter, Color.white, new Vector2(12f, 6f), new Vector2(-12f, -6f));
            label.text = labelText;
            return button;
        }

        private static (Slider, Text) CreateStatBar(
            string name,
            Transform parent,
            Font font,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color fillColor)
        {
            GameObject root = CreateUiObject(name, parent);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = offsetMin;
            rootRect.offsetMax = offsetMax;

            Image bg = root.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.14f);
            bg.raycastTarget = false;

            GameObject fillArea = CreateUiObject("FillArea", root.transform);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;

            GameObject fill = CreateUiObject("Fill", fillArea.transform);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            Slider slider = root.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fillRect;
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.value = 100f;

            Text label = CreateLabel("ValueText", root.transform, font, 20, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.zero);
            return (slider, label);
        }

        private static GameObject CreateBox(
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 scale,
            Material material,
            bool withCollider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPosition;
            box.transform.localScale = scale;

            if (!withCollider)
            {
                Collider col = box.GetComponent<Collider>();
                if (col != null)
                {
                    Object.DestroyImmediate(col);
                }
            }

            if (material != null)
            {
                MeshRenderer renderer = box.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = material;
                }
            }

            return box;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Material GetOrCreateUrpMaterial(string matName, Color color)
        {
            string assetPath = $"{GreyboxMatFolder}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureParentFolderExists(assetPath);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else
            {
                mat.color = color;
            }

            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static void EnsureParentFolderExists(string assetPath)
        {
            string directory = System.IO.Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(directory) && !System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }
        }
    }
}
