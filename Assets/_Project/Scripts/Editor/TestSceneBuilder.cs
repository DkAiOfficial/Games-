using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using MafiaHero.CameraSystem;
using MafiaHero.Controls;
using MafiaHero.Core;
using MafiaHero.Player;
using MafiaHero.Powers;
using MafiaHero.Testing;
using MafiaHero.UI;
using MafiaHero.World;

namespace MafiaHero.EditorTools
{
    /// <summary>
    /// Menu: MafiaHero > Build Test Scene (Phase 1 + 2)
    /// Generates a fully wired test scene: city blocks, river with WaterZone, placeholder player
    /// (Superhero + Robot visuals, FormController, all 3 powers), TimeManager, test targets
    /// (dummies, car, drone, crates), cameras, minimap and the complete mobile HUD.
    /// Safe to run again (it regenerates the scene file).
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/Phase2_Test.unity";
        private const string MinimapRtPath = Root + "/Art/MinimapRT.renderTexture";

        private static Font font;
        private static Sprite knobSprite;
        private static Sprite panelSprite;

        [MenuItem("MafiaHero/Build Test Scene (Phase 1 + 2)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolders();
            int minimapLayer = EnsureLayer("Minimap");

            font = LoadFont();
            knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            panelSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Object.DestroyImmediate(c.gameObject); // we create our own camera

            var light = Object.FindFirstObjectByType<Light>();
            if (light)
            {
                light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                light.shadows = LightShadows.Soft;
                light.intensity = 1.1f;
            }

            BuildWorld();

            // ---------- Systems ----------
            var systems = new GameObject("GameSystems");
            var hub = systems.AddComponent<PlayerInputHub>();
            systems.AddComponent<TimeManager>();

            // ---------- Player ----------
            var player = BuildPlayer(out Transform visualRoot);

            // ---------- Cameras ----------
            var mainCam = BuildMainCamera(player, hub, minimapLayer);
            var rt = BuildMinimapCamera(player.transform, mainCam.transform);

            Set(player, "cameraTransform", mainCam.transform);
            Set(player, "input", hub);
            Set(player, "visualRoot", visualRoot);

            // ---------- Phase 2 test targets (red dots on minimap) ----------
            BuildTestTargets();
            SetInt(player.GetComponent<EnergyBlastPower>(), "hitMask", ~((1 << minimapLayer) | (1 << 2)));

            // ---------- HUD ----------
            BuildHUD(hub, player, rt);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[MafiaHero] Phase 1 + 2 test scene built at " + ScenePath + ". Press Play!");
        }

        // =====================================================================
        // WORLD
        // =====================================================================
        private static void BuildWorld()
        {
            var world = new GameObject("World").transform;

            Material ground = Mat("M_Ground", new Color(0.32f, 0.36f, 0.30f));
            Material road = Mat("M_Road", new Color(0.12f, 0.12f, 0.13f));
            Material bed = Mat("M_Riverbed", new Color(0.35f, 0.30f, 0.22f));
            Material water = Mat("M_Water", new Color(0.10f, 0.35f, 0.65f), 0.9f);
            Material[] buildingMats =
            {
                Mat("M_Building_Glass", new Color(0.35f, 0.45f, 0.55f), 0.8f),
                Mat("M_Building_Concrete", new Color(0.6f, 0.6f, 0.58f)),
                Mat("M_Building_Dark", new Color(0.22f, 0.24f, 0.28f), 0.6f)
            };

            // Ground split by a river that runs along Z (x = -10..10)
            Box("Ground_West", world, new Vector3(-60f, -0.5f, 0f), new Vector3(100f, 1f, 200f), ground);
            Box("Ground_East", world, new Vector3(60f, -0.5f, 0f), new Vector3(100f, 1f, 200f), ground);
            Box("Riverbed", world, new Vector3(0f, -8.5f, 0f), new Vector3(20f, 1f, 200f), bed);

            // Ramp out of the river (walk / swim out)
            var ramp = Box("River_Ramp", world, new Vector3(0f, -4f, 60f), new Vector3(20f, 1f, 24f), ground);
            ramp.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);

            // Roads (visual only)
            Box("Road_West_NS", world, new Vector3(-60f, 0.01f, 0f), new Vector3(12f, 0.02f, 200f), road, false);
            Box("Road_West_EW", world, new Vector3(-60f, 0.01f, 0f), new Vector3(100f, 0.02f, 12f), road, false);
            Box("Road_East_NS", world, new Vector3(60f, 0.01f, 0f), new Vector3(12f, 0.02f, 200f), road, false);
            Box("Road_East_EW", world, new Vector3(60f, 0.01f, 0f), new Vector3(100f, 0.02f, 12f), road, false);
            Box("Bridge", world, new Vector3(0f, -0.25f, -60f), new Vector3(22f, 0.5f, 12f), road);

            // Water: trigger volume (top = surface at y -0.3) + visual surface
            var waterGo = new GameObject("WaterZone_River");
            waterGo.transform.SetParent(world, false);
            waterGo.transform.position = new Vector3(0f, -4.15f, 0f);
            var box = waterGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(20f, 7.7f, 200f);
            waterGo.AddComponent<WaterZone>();
            Box("WaterSurface", waterGo.transform, new Vector3(0f, 3.85f, 0f), new Vector3(20f, 0.05f, 200f), water, false);

            // Skyscraper placeholders
            var rng = new System.Random(42);
            var cityRoot = new GameObject("City_Buildings").transform;
            cityRoot.SetParent(world, false);
            float[] xs = { -100f, -80f, -40f, -20f, 20f, 40f, 80f, 100f };
            float[] zs = { -80f, -40f, -20f, 20f, 40f, 80f };
            foreach (float x in xs)
            foreach (float z in zs)
            {
                float h = 12f + (float)rng.NextDouble() * 70f;
                float w = 10f + (float)rng.NextDouble() * 3f;
                var mat = buildingMats[rng.Next(buildingMats.Length)];
                Box($"Skyscraper_{x}_{z}", cityRoot, new Vector3(x, h * 0.5f, z), new Vector3(w, h, w), mat);
            }
        }

        // =====================================================================
        // PLAYER
        // =====================================================================
        private static PlayerController BuildPlayer(out Transform visualRoot)
        {
            var p = new GameObject("Player");
            p.tag = "Player";
            p.transform.SetPositionAndRotation(new Vector3(-60f, 0.05f, -30f), Quaternion.identity);

            var cc = p.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 1f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.4f;
            cc.skinWidth = 0.05f;

            p.AddComponent<Health>();
            var pc = p.AddComponent<PlayerController>();

            visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(p.transform, false);
            visualRoot.localPosition = new Vector3(0f, 1f, 0f);

            // ===== PlayerHumanPrefab slot -> replace children with your realistic character later =====
            var human = new GameObject("PlayerHumanPrefab").transform;
            human.SetParent(visualRoot, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body_Placeholder";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(human, false);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            body.GetComponent<Renderer>().sharedMaterial = Mat("M_Player_Suit", new Color(0.08f, 0.08f, 0.1f), 0.6f);

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Visor_FacingIndicator";
            Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.transform.SetParent(human, false);
            visor.transform.localPosition = new Vector3(0f, 0.6f, 0.3f);
            visor.transform.localScale = new Vector3(0.5f, 0.15f, 0.2f);
            visor.GetComponent<Renderer>().sharedMaterial = Mat("M_Player_Visor", new Color(1f, 0.75f, 0.1f), 0.9f);

            var sash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sash.name = "MafiaSash";
            Object.DestroyImmediate(sash.GetComponent<Collider>());
            sash.transform.SetParent(human, false);
            sash.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            sash.transform.localScale = new Vector3(0.85f, 0.12f, 0.85f);
            sash.GetComponent<Renderer>().sharedMaterial = Mat("M_Player_Sash", new Color(0.7f, 0.05f, 0.05f));

            // ===== PlayerRobotPrefab slot (3.2 m tall, centered on VisualRoot) =====
            var robot = BuildRobotVisual(visualRoot);
            robot.SetActive(false);

            var form = p.AddComponent<FormController>();
            Set(form, "humanVisual", human.gameObject);
            Set(form, "robotVisual", robot);

            p.AddComponent<EnergyBlastPower>();
            p.AddComponent<FreezePower>();
            p.AddComponent<TimeStopPower>();

            p.AddComponent<MinimapIcon>().Configure(MinimapIcon.Shape.Arrow, Color.white, 7f);
            return pc;
        }

        private static GameObject BuildRobotVisual(Transform visualRoot)
        {
            var robot = new GameObject("PlayerRobotPrefab").transform;
            robot.SetParent(visualRoot, false);
            Material steel = Mat("M_Robot_Steel", new Color(0.55f, 0.58f, 0.62f), 0.7f);
            Material dark = Mat("M_Robot_Dark", new Color(0.15f, 0.16f, 0.18f), 0.5f);
            Material eye = Mat("M_Robot_Eye", new Color(1f, 0.25f, 0.1f), 0.9f);

            // Local space: VisualRoot is at the body center (1.6 m), so y = -1.6 is the feet.
            Part("Torso", robot, new Vector3(0f, 0.35f, 0f), new Vector3(1.4f, 1.3f, 0.9f), steel);
            Part("Chest_Core", robot, new Vector3(0f, 0.45f, 0.46f), new Vector3(0.45f, 0.45f, 0.05f), eye);
            Part("Head", robot, new Vector3(0f, 1.3f, 0f), new Vector3(0.6f, 0.5f, 0.6f), dark);
            Part("Eye_Visor", robot, new Vector3(0f, 1.32f, 0.31f), new Vector3(0.45f, 0.12f, 0.05f), eye);
            Part("Shoulder_L", robot, new Vector3(-0.95f, 0.95f, 0f), new Vector3(0.6f, 0.35f, 0.7f), dark);
            Part("Shoulder_R", robot, new Vector3(0.95f, 0.95f, 0f), new Vector3(0.6f, 0.35f, 0.7f), dark);
            Part("Arm_L", robot, new Vector3(-0.95f, 0.15f, 0f), new Vector3(0.4f, 1.3f, 0.45f), steel);
            Part("Arm_R", robot, new Vector3(0.95f, 0.15f, 0f), new Vector3(0.4f, 1.3f, 0.45f), steel);
            Part("Hips", robot, new Vector3(0f, -0.45f, 0f), new Vector3(1.1f, 0.35f, 0.7f), dark);
            Part("Leg_L", robot, new Vector3(-0.35f, -1.05f, 0f), new Vector3(0.45f, 1.1f, 0.5f), steel);
            Part("Leg_R", robot, new Vector3(0.35f, -1.05f, 0f), new Vector3(0.45f, 1.1f, 0.5f), steel);
            return robot.gameObject;
        }

        private static GameObject Part(string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            return Box(name, parent, pos, scale, m, false);
        }

        private static void BuildTestTargets()
        {
            var root = new GameObject("Phase2_TestTargets").transform;
            Material civ = Mat("M_Civilian_Placeholder", new Color(0.9f, 0.55f, 0.2f));
            Material carBody = Mat("M_Car_Placeholder", new Color(0.1f, 0.2f, 0.65f));
            Material carTop = Mat("M_Car_Roof", new Color(0.92f, 0.92f, 0.95f));
            Material siren = Mat("M_Car_Siren", new Color(1f, 0.1f, 0.1f), 0.9f);
            Material droneMat = Mat("M_Drone_Placeholder", new Color(0.2f, 0.2f, 0.22f), 0.6f);
            Material crateMat = Mat("M_Crate", new Color(0.55f, 0.38f, 0.2f));

            // ---- Pedestrian dummies ----
            Vector3[] dummyPos = { new Vector3(-64f, 1f, -12f), new Vector3(-57f, 1f, -8f), new Vector3(-62f, 1f, -3f) };
            for (int i = 0; i < dummyPos.Length; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                d.name = "TestDummy_" + (i + 1);
                d.transform.SetParent(root, false);
                d.transform.position = dummyPos[i];
                d.GetComponent<Renderer>().sharedMaterial = civ;
                var rb = d.AddComponent<Rigidbody>();
                rb.mass = 70f;
                d.AddComponent<Health>();
                var ai = d.AddComponent<TestDummyAI>();
                var fr = d.AddComponent<Freezable>();
                SetArray(fr, "behavioursToDisable", new Object[] { ai });
                d.AddComponent<TestRespawner>();
                d.AddComponent<MinimapIcon>().Configure(MinimapIcon.Shape.Dot, Color.red, 5f);
            }

            // ---- Test car (PoliceCarPrefab slot placeholder) ----
            var car = new GameObject("TestCar_Placeholder");
            car.transform.SetParent(root, false);
            car.transform.position = new Vector3(-60f, 0f, 3f);
            car.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var carBox = car.AddComponent<BoxCollider>();
            carBox.center = new Vector3(0f, 0.75f, 0f);
            carBox.size = new Vector3(2f, 1.5f, 4.4f);
            Part("Body", car.transform, new Vector3(0f, 0.6f, 0f), new Vector3(2f, 0.8f, 4.4f), carBody);
            Part("Cabin", car.transform, new Vector3(0f, 1.25f, -0.2f), new Vector3(1.8f, 0.55f, 2.2f), carTop);
            Part("Siren", car.transform, new Vector3(0f, 1.6f, -0.2f), new Vector3(1f, 0.15f, 0.3f), siren);
            var carRb = car.AddComponent<Rigidbody>();
            carRb.isKinematic = true;
            var carHp = car.AddComponent<Health>();
            SetFloat(carHp, "maxHealth", 150f);
            var mover = car.AddComponent<TestPatrolMover>();
            var carFr = car.AddComponent<Freezable>();
            SetArray(carFr, "behavioursToDisable", new Object[] { mover });
            var carResp = car.AddComponent<TestRespawner>();
            SetBool(carResp, "explodeAndHide", true);
            car.AddComponent<MinimapIcon>().Configure(MinimapIcon.Shape.Dot, Color.red, 6f);

            // ---- Test drone (DronePrefab slot placeholder) ----
            var drone = new GameObject("TestDrone_Placeholder");
            drone.transform.SetParent(root, false);
            drone.transform.position = new Vector3(-56f, 7f, -16f);
            var dBox = drone.AddComponent<BoxCollider>();
            dBox.size = new Vector3(1.6f, 0.4f, 1.6f);
            Part("Body", drone.transform, Vector3.zero, new Vector3(0.8f, 0.25f, 0.8f), droneMat);
            Part("Eye", drone.transform, new Vector3(0f, -0.05f, 0.41f), new Vector3(0.25f, 0.1f, 0.05f), siren);
            var rotors = new Transform[4];
            Vector3[] rp = { new Vector3(0.6f, 0.15f, 0.6f), new Vector3(-0.6f, 0.15f, 0.6f), new Vector3(0.6f, 0.15f, -0.6f), new Vector3(-0.6f, 0.15f, -0.6f) };
            for (int i = 0; i < 4; i++)
                rotors[i] = Part("Rotor_" + (i + 1), drone.transform, rp[i], new Vector3(0.7f, 0.03f, 0.08f), droneMat).transform;
            var dHp = drone.AddComponent<Health>();
            SetFloat(dHp, "maxHealth", 60f);
            var hover = drone.AddComponent<TestDroneHover>();
            SetArray(hover, "rotors", rotors);
            var dFr = drone.AddComponent<Freezable>();
            SetArray(dFr, "behavioursToDisable", new Object[] { hover });
            var dResp = drone.AddComponent<TestRespawner>();
            SetBool(dResp, "explodeAndHide", true);
            drone.AddComponent<MinimapIcon>().Configure(MinimapIcon.Shape.Dot, Color.red, 4f);

            // ---- Destructible crates (physics props) ----
            for (int i = 0; i < 6; i++)
            {
                int row = i < 3 ? 0 : (i < 5 ? 1 : 2);
                float x = -51f + (i < 3 ? (i - 1) * 1.3f : (i < 5 ? (i - 3.5f) * 1.3f : 0f));
                var c = Box("Crate_" + (i + 1), root, new Vector3(x, 0.6f + row * 1.2f, -24f), Vector3.one * 1.2f, crateMat);
                var rb = c.AddComponent<Rigidbody>();
                rb.mass = 15f;
                var hp = c.AddComponent<Health>();
                SetFloat(hp, "maxHealth", 40f);
                c.AddComponent<DestructibleProp>();
                c.AddComponent<Freezable>();
            }
        }

        // =====================================================================
        // CAMERAS
        // =====================================================================
        private static Camera BuildMainCamera(PlayerController player, PlayerInputHub hub, int minimapLayer)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 5000f;
            cam.cullingMask = ~(1 << minimapLayer);
            go.transform.position = player.transform.position + new Vector3(-6f, 3f, 0f);

            var tpc = go.AddComponent<ThirdPersonCamera>();
            Set(tpc, "target", player.transform);
            Set(tpc, "player", player);
            Set(tpc, "input", hub);
            SetInt(tpc, "collisionMask", ~((1 << minimapLayer) | (1 << 2)));
            return cam;
        }

        private static RenderTexture BuildMinimapCamera(Transform player, Transform mainCam)
        {
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(MinimapRtPath);
            if (!rt)
            {
                rt = new RenderTexture(512, 512, 16) { name = "MinimapRT" };
                AssetDatabase.CreateAsset(rt, MinimapRtPath);
            }

            var go = new GameObject("MinimapCamera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.1f);
            cam.targetTexture = rt;
            cam.depth = -10;
            cam.farClipPlane = 5000f;
            go.transform.SetPositionAndRotation(player.position + Vector3.up * 150f, Quaternion.Euler(90f, 0f, 0f));

            var mm = go.AddComponent<MinimapCamera>();
            Set(mm, "target", player);
            Set(mm, "rotationReference", mainCam);
            return rt;
        }

        // =====================================================================
        // HUD
        // =====================================================================
        private static void BuildHUD(PlayerInputHub hub, PlayerController player, RenderTexture minimapRt)
        {
            // EventSystem (supports both input backends)
            var es = new GameObject("EventSystem", typeof(EventSystem));
            AddInputModule(es);

            var canvasGo = new GameObject("HUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var safe = Stretch("SafeArea", canvasGo.transform, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();

            // ---- Look area (right side, behind buttons) ----
            var look = Stretch("TouchLookArea", safe, new Vector2(0.35f, 0f), Vector2.one);
            AddImage(look, new Color(0f, 0f, 0f, 0f), null, true);
            var lookArea = look.gameObject.AddComponent<TouchLookArea>();

            // ---- Bottom-Left joystick ----
            var joyBg = Rect("Joystick", safe, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(240f, 240f), new Vector2(300f, 300f));
            AddImage(joyBg, new Color(1f, 1f, 1f, 0.22f), knobSprite, true);
            var handle = Rect("Handle", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
            AddImage(handle, new Color(1f, 1f, 1f, 0.75f), knobSprite, false);
            var joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            Set(joystick, "background", joyBg);
            Set(joystick, "handle", handle);

            hub.SetTouchSources(joystick, lookArea);
            Set(hub, "moveJoystick", joystick);
            Set(hub, "lookArea", lookArea);

            // ---- Top-Left: health, form, minimap, speed ----
            var tl = new Vector2(0f, 1f);
            var hpBg = Rect("HealthBar", safe, tl, tl, new Vector2(30f, -30f), new Vector2(380f, 32f));
            AddImage(hpBg, new Color(0f, 0f, 0f, 0.65f), panelSprite, false);
            var hpFill = Stretch("Fill", hpBg, Vector2.zero, Vector2.one);
            hpFill.offsetMin = new Vector2(3f, 3f);
            hpFill.offsetMax = new Vector2(-3f, -3f);
            var hpFillImg = AddImage(hpFill, new Color(0.2f, 0.85f, 0.3f), null, false);
            var hpLabel = Stretch("Label", hpBg, Vector2.zero, Vector2.one);
            AddText(hpLabel, "HEALTH", 20, TextAnchor.MiddleCenter, Color.white);

            var form = Rect("FormText", safe, tl, tl, new Vector2(30f, -68f), new Vector2(420f, 36f));
            var formText = AddText(form, "FORM: MAFIA HERO", 26, TextAnchor.MiddleLeft, new Color(1f, 0.8f, 0.2f));

            var mapFrame = Rect("Minimap", safe, tl, tl, new Vector2(30f, -110f), new Vector2(270f, 270f));
            AddImage(mapFrame, new Color(0f, 0f, 0f, 0.75f), panelSprite, false);
            var mapImg = Stretch("MinimapView", mapFrame, Vector2.zero, Vector2.one);
            mapImg.offsetMin = new Vector2(6f, 6f);
            mapImg.offsetMax = new Vector2(-6f, -6f);
            var raw = mapImg.gameObject.AddComponent<RawImage>();
            raw.texture = minimapRt;
            raw.raycastTarget = false;

            var speed = Rect("SpeedText", safe, tl, tl, new Vector2(30f, -388f), new Vector2(520f, 32f));
            var speedText = AddText(speed, "", 22, TextAnchor.MiddleLeft, Color.white);

            // ---- Top-Center: objective + toast ----
            var tc = new Vector2(0.5f, 1f);
            var objBg = Rect("Objective", safe, tc, tc, new Vector2(0f, -25f), new Vector2(1000f, 54f));
            AddImage(objBg, new Color(0f, 0f, 0f, 0.5f), panelSprite, false);
            var objTxtRt = Stretch("Text", objBg, Vector2.zero, Vector2.one);
            var objText = AddText(objTxtRt, "", 28, TextAnchor.MiddleCenter, Color.white);

            var toast = Rect("Toast", safe, tc, tc, new Vector2(0f, -92f), new Vector2(1000f, 40f));
            var toastText = AddText(toast, "", 26, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));

            // ---- Top-Right: wanted ----
            var tr = new Vector2(1f, 1f);
            var wantedLbl = Rect("WantedLabel", safe, tr, tr, new Vector2(-30f, -20f), new Vector2(340f, 30f));
            AddText(wantedLbl, "WANTED", 22, TextAnchor.MiddleRight, Color.white);
            var stars = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var s = Rect("Star_" + (i + 1), safe, tr, new Vector2(0.5f, 0.5f),
                    new Vector2(-55f - (4 - i) * 58f, -80f), new Vector2(38f, 38f));
                s.localRotation = Quaternion.Euler(0f, 0f, 45f);
                stars[i] = AddImage(s, new Color(1f, 1f, 1f, 0.2f), panelSprite, false);
            }
            var siren = Rect("SirenIcon", safe, tr, new Vector2(0.5f, 0.5f), new Vector2(-55f - 5 * 58f - 10f, -80f), new Vector2(46f, 46f));
            var sirenImg = AddImage(siren, new Color(1f, 1f, 1f, 0.15f), knobSprite, false);

            // ---- Bottom-Right: action cluster ----
            var cluster = Stretch("ActionCluster", safe, Vector2.zero, Vector2.one);
            var flight = RoundButton("Btn_SupersonicFlight", cluster, new Vector2(-160f, 170f), 180f, "FLIGHT", new Color(0.15f, 0.45f, 0.95f, 0.9f), out Text flightLbl);
            var blast = RoundButton("Btn_EnergyBlast", cluster, new Vector2(-390f, 110f), 130f, "BLAST", new Color(1f, 0.42f, 0.1f, 0.9f), out _);
            var jump = RoundButton("Btn_Jump", cluster, new Vector2(-560f, 90f), 110f, "JUMP", new Color(0.25f, 0.25f, 0.28f, 0.85f), out _);
            var freeze = RoundButton("Btn_Freeze", cluster, new Vector2(-370f, 300f), 120f, "FREEZE", new Color(0.1f, 0.55f, 0.8f, 0.9f), out _);
            var timeStop = RoundButton("Btn_TimeStop", cluster, new Vector2(-230f, 420f), 120f, "TIME\nSTOP", new Color(0.5f, 0.25f, 0.85f, 0.9f), out _);
            var robot = RoundButton("Btn_RobotTransform", cluster, new Vector2(-85f, 420f), 110f, "ROBOT", new Color(0.4f, 0.45f, 0.5f, 0.9f), out Text robotLbl);
            var flyUp = RoundHold("Btn_FlyUp", cluster, new Vector2(-740f, 290f), 110f, "FLY\nUP", new Color(0.15f, 0.6f, 0.4f, 0.9f), out Text upLbl);
            var flyDown = RoundHold("Btn_FlyDown", cluster, new Vector2(-740f, 150f), 110f, "FLY\nDOWN", new Color(0.15f, 0.6f, 0.4f, 0.9f), out Text downLbl);

            // ---- Cooldown overlays (Phase 2) ----
            CooldownOverlay(blast, player.GetComponent<EnergyBlastPower>());
            CooldownOverlay(freeze, player.GetComponent<FreezePower>());
            CooldownOverlay(timeStop, player.GetComponent<TimeStopPower>());
            CooldownOverlay(robot, player.GetComponent<FormController>());

            // ---- Crosshair (aim reference for Blast / Freeze) ----
            var cross = Rect("Crosshair", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            AddImage(cross, new Color(1f, 1f, 1f, 0.8f), knobSprite, false);

            // ---- Time Stop screen tint + countdown (behind everything) ----
            var tint = Stretch("TimeStopOverlay", canvasGo.transform, Vector2.zero, Vector2.one);
            tint.SetAsFirstSibling();
            var tintImg = AddImage(tint, new Color(0.45f, 0.35f, 0.9f, 0.28f), null, false);
            tintImg.enabled = false;
            var countdown = Rect("TimeStopCountdown", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(800f, 70f));
            var countdownText = AddText(countdown, "", 46, TextAnchor.MiddleCenter, new Color(0.85f, 0.8f, 1f));
            countdownText.enabled = false;

            // ---- HUDManager wiring ----
            var hud = canvasGo.AddComponent<HUDManager>();
            Set(hud, "player", player);
            Set(hud, "playerHealth", player.GetComponent<Health>());
            Set(hud, "input", hub);
            Set(hud, "healthFill", hpFill);
            Set(hud, "healthFillImage", hpFillImg);
            Set(hud, "formText", formText);
            Set(hud, "speedText", speedText);
            Set(hud, "objectiveText", objText);
            Set(hud, "toastText", toastText);
            SetArray(hud, "wantedStars", stars);
            Set(hud, "sirenIcon", sirenImg);
            Set(hud, "flightButton", flight);
            Set(hud, "flightButtonLabel", flightLbl);
            Set(hud, "jumpButton", jump);
            Set(hud, "flyUpButton", flyUp);
            Set(hud, "flyDownButton", flyDown);
            Set(hud, "flyUpLabel", upLbl);
            Set(hud, "flyDownLabel", downLbl);
            Set(hud, "blastButton", blast);
            Set(hud, "freezeButton", freeze);
            Set(hud, "timeStopButton", timeStop);
            Set(hud, "robotButton", robot);
            Set(hud, "robotButtonLabel", robotLbl);
            Set(hud, "formController", player.GetComponent<FormController>());
            Set(hud, "timeStopOverlay", tintImg);
            Set(hud, "timeStopCountdown", countdownText);
        }

        private static void CooldownOverlay(Button button, MonoBehaviour source)
        {
            var rt = (RectTransform)button.transform;
            var overlay = Stretch("CooldownOverlay", rt, Vector2.zero, Vector2.one);
            overlay.SetSiblingIndex(0); // above button image, below label
            var img = AddImage(overlay, new Color(0f, 0f, 0f, 0.6f), knobSprite, false);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = false;
            img.fillAmount = 0f;
            img.enabled = false;

            var cdRt = Stretch("CooldownText", rt, new Vector2(0f, 0f), new Vector2(1f, 0.38f));
            var cdText = AddText(cdRt, "", 18, TextAnchor.MiddleCenter, new Color(1f, 1f, 0.7f));

            var ui = button.gameObject.AddComponent<PowerButtonUI>();
            Set(ui, "cooldownSource", source);
            Set(ui, "cooldownOverlay", img);
            Set(ui, "cooldownText", cdText);
        }

        private static void AddInputModule(GameObject es)
        {
            bool legacyAvailable = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            legacyAvailable = true;
#endif
            System.Type newModule = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
#if ENABLE_INPUT_SYSTEM
            if (newModule != null)
            {
                es.AddComponent(newModule);
                return;
            }
#endif
            if (legacyAvailable || newModule == null) es.AddComponent<StandaloneInputModule>();
            else es.AddComponent(newModule);
        }

        // =====================================================================
        // UI helpers
        // =====================================================================
        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform Stretch(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Image AddImage(RectTransform rt, Color c, Sprite sprite, bool raycast)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = c;
            img.raycastTarget = raycast;
            if (sprite && sprite == panelSprite) img.type = Image.Type.Sliced;
            return img;
        }

        private static Text AddText(RectTransform rt, string text, int size, TextAnchor align, Color c)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = c;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private static Button RoundButton(string name, Transform parent, Vector2 pos, float size, string label, Color c, out Text labelText)
        {
            var rt = Rect(name, parent, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = AddImage(rt, c, knobSprite, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            labelText = AddText(Stretch("Label", rt, Vector2.zero, Vector2.one), label, size >= 150f ? 28 : 20, TextAnchor.MiddleCenter, Color.white);
            return b;
        }

        private static HoldButton RoundHold(string name, Transform parent, Vector2 pos, float size, string label, Color c, out Text labelText)
        {
            var rt = Rect(name, parent, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            AddImage(rt, c, knobSprite, true);
            var h = rt.gameObject.AddComponent<HoldButton>();
            labelText = AddText(Stretch("Label", rt, Vector2.zero, Vector2.one), label, 20, TextAnchor.MiddleCenter, Color.white);
            return h;
        }

        // =====================================================================
        // Asset / project helpers
        // =====================================================================
        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool keepCollider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static Material Mat(string name, Color c, float smoothness = 0.2f)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(LitShader());
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Shader LitShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit");
                if (!s) s = Shader.Find("HDRP/Lit");
                if (s) return s;
                if (rp.defaultShader) return rp.defaultShader;
            }
            return Shader.Find("Standard");
        }

        private static Font LoadFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { /* older Unity */ }
            if (!f)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { /* newer Unity */ }
            }
            return f;
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                Root + "/Scenes", Root + "/Materials", Root + "/Art",
                Root + "/Prefabs/Player", Root + "/Prefabs/Police", Root + "/Prefabs/Vehicles",
                Root + "/Prefabs/NPC", Root + "/Prefabs/Aerial"
            };
            foreach (var f in folders)
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            AssetDatabase.Refresh();
        }

        private static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;

            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return 0;
            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < 32; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }
            Debug.LogWarning("[MafiaHero] No free layer slot for '" + layerName + "'.");
            return 0;
        }

        private static void AddSceneToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path))
            {
                list.Insert(0, new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogError($"[MafiaHero] Property '{property}' not found on {target.GetType().Name}");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string property, int value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) return;
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[MafiaHero] Property '{property}' not found on {target.GetType().Name}"); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[MafiaHero] Property '{property}' not found on {target.GetType().Name}"); return; }
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
