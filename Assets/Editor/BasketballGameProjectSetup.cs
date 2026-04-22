using System.IO;
using BasketballGameExam.Core;
using BasketballGameExam.Feedback;
using BasketballGameExam.Gameplay;
using BasketballGameExam.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BasketballGameExam.Editor
{
    public static class BasketballGameProjectSetup
    {
        private const string GeneratedRoot = "Assets/Generated";
        private const string MaterialsFolder = GeneratedRoot + "/Materials";
        private const string PhysicsFolder = GeneratedRoot + "/Physics";
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Basketball/Generate Game Scene")]
        public static void GenerateProject()
        {
            EnsureFolders();

            var uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            var floorMaterial = CreateMaterial(AssetPath(MaterialsFolder, "CourtFloor.mat"), new Color(0.18f, 0.22f, 0.26f));
            var wallMaterial = CreateMaterial(AssetPath(MaterialsFolder, "CourtWall.mat"), new Color(0.12f, 0.16f, 0.2f));
            var rackMaterial = CreateMaterial(AssetPath(MaterialsFolder, "Rack.mat"), new Color(0.85f, 0.42f, 0.18f));
            var boardMaterial = CreateMaterial(AssetPath(MaterialsFolder, "Backboard.mat"), new Color(0.85f, 0.88f, 0.93f));
            var rimMaterial = CreateMaterial(AssetPath(MaterialsFolder, "Rim.mat"), new Color(0.92f, 0.34f, 0.16f));
            var poleMaterial = CreateMaterial(AssetPath(MaterialsFolder, "Pole.mat"), new Color(0.38f, 0.41f, 0.45f));
            var ballMaterial = CreateMaterial(AssetPath(MaterialsFolder, "Basketball.mat"), new Color(0.92f, 0.46f, 0.12f));
            var zoneMaterial = CreateMaterial(AssetPath(MaterialsFolder, "TrickZone.mat"), new Color(0.2f, 0.95f, 0.4f));

            var floorPhysics = CreatePhysicMaterial(AssetPath(PhysicsFolder, "CourtFloor.physicMaterial"), 0.65f, 0.65f, 0.34f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);
            var wallPhysics = CreatePhysicMaterial(AssetPath(PhysicsFolder, "CourtWall.physicMaterial"), 0.5f, 0.5f, 0.52f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);
            var rimPhysics = CreatePhysicMaterial(AssetPath(PhysicsFolder, "Rim.physicMaterial"), 0.16f, 0.16f, 0.82f, PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Maximum);
            var boardPhysics = CreatePhysicMaterial(AssetPath(PhysicsFolder, "Backboard.physicMaterial"), 0.42f, 0.42f, 0.3f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);
            var ballPhysics = CreatePhysicMaterial(AssetPath(PhysicsFolder, "Ball.physicMaterial"), 0.5f, 0.5f, 0.76f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
            RenderSettings.fog = false;

            var sceneRoot = new GameObject("BasketballGame");
            var environmentRoot = CreateChild(sceneRoot.transform, "Environment");
            var systemsRoot = CreateChild(sceneRoot.transform, "Systems");
            var uiRoot = CreateChild(sceneRoot.transform, "UI");

            CreateLighting(environmentRoot);
            CreateCourt(environmentRoot, floorMaterial, floorPhysics, wallMaterial, wallPhysics);

            var rackRoot = CreateChild(environmentRoot, "BallRack");
            rackRoot.position = new Vector3(0f, 0f, 1.9f);
            CreateRack(rackRoot, rackMaterial);

            var ballSpawn = CreateChild(rackRoot, "BallSpawn");
            ballSpawn.localPosition = new Vector3(0f, 0.34f, 0f);

            var trickZone = CreateTrickShotZone(environmentRoot, zoneMaterial);
            var hoopBuild = CreateHoop(environmentRoot, boardMaterial, rimMaterial, poleMaterial, rimPhysics, boardPhysics);

            var ball = CreateBall(environmentRoot, ballMaterial, ballPhysics, ballSpawn);
            var respawnController = CreateRespawnController(systemsRoot, ball, ballSpawn);
            var session = CreateGameSession(systemsRoot, hoopBuild.ScoreTrigger, respawnController, hoopBuild.Mover);
            var shotCalculator = CreateShotCalculator(systemsRoot, hoopBuild.Target);

            var playerBuild = CreatePlayerRig(environmentRoot, shotCalculator, trickZone, respawnController);
            var feedback = CreateFeedbackDirector(systemsRoot, ball, session, playerBuild.CameraEffects);
            var hud = CreateHud(uiRoot, uiFont, uiSprite, session, playerBuild.BallController, trickZone);

            Undo.RegisterCreatedObjectUndo(sceneRoot, "Generate Basketball Scene");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.ImportAsset(ScenePath);
            var sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
                {
                    guid = new GUID(sceneGuid)
                }
            };
            AssetDatabase.SaveAssets();

            var buildSettingsPath = Path.Combine(Directory.GetCurrentDirectory(), "ProjectSettings", "EditorBuildSettings.asset");
            if (File.Exists(buildSettingsPath))
            {
                var buildSettingsText = File.ReadAllText(buildSettingsPath);
                const string emptyGuid = "guid: 00000000000000000000000000000000";
                if (buildSettingsText.Contains(emptyGuid))
                {
                    buildSettingsText = buildSettingsText.Replace(emptyGuid, $"guid: {sceneGuid}");
                    File.WriteAllText(buildSettingsPath, buildSettingsText);
                }
            }

            AssetDatabase.Refresh();

            Selection.activeObject = hud.gameObject;
            Debug.Log("Basketball project scene generated.");
        }

        public static void GenerateProjectBatchMode()
        {
            GenerateProject();
            EditorApplication.Exit(0);
        }

        private static void CreateLighting(Transform parent)
        {
            var lightObject = new GameObject("Directional Light");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.97f, 0.92f);
        }

        private static void CreateCourt(Transform parent, Material floorMaterial, PhysicsMaterial floorPhysics, Material wallMaterial, PhysicsMaterial wallPhysics)
        {
            var floor = CreatePrimitive(PrimitiveType.Cube, "Floor", parent, new Vector3(0f, -0.1f, 1f), Quaternion.identity, new Vector3(17.5f, 0.2f, 23f), floorMaterial, floorPhysics);
            floor.AddComponent<ImpactSurface>();
            var floorSurface = floor.GetComponent<ImpactSurface>();
            SerializedObject floorSerialized = new SerializedObject(floorSurface);
            floorSerialized.FindProperty("<SurfaceType>k__BackingField").enumValueIndex = (int)ImpactSurfaceType.Floor;
            floorSerialized.FindProperty("<FeedbackMultiplier>k__BackingField").floatValue = 0.85f;
            floorSerialized.ApplyModifiedPropertiesWithoutUndo();

            CreateWall(parent, "BackWall", new Vector3(0f, 1.1f, 12.4f), new Vector3(17.8f, 2.2f, 0.4f), wallMaterial, wallPhysics);
            CreateWall(parent, "FrontWall", new Vector3(0f, 1.1f, -10.4f), new Vector3(17.8f, 2.2f, 0.4f), wallMaterial, wallPhysics);
            CreateWall(parent, "LeftWall", new Vector3(-8.9f, 1.1f, 1f), new Vector3(0.4f, 2.2f, 23f), wallMaterial, wallPhysics);
            CreateWall(parent, "RightWall", new Vector3(8.9f, 1.1f, 1f), new Vector3(0.4f, 2.2f, 23f), wallMaterial, wallPhysics);
        }

        private static void CreateWall(Transform parent, string name, Vector3 position, Vector3 scale, Material material, PhysicsMaterial physicMaterial)
        {
            var wall = CreatePrimitive(PrimitiveType.Cube, name, parent, position, Quaternion.identity, scale, material, physicMaterial);
            var wallSurface = wall.AddComponent<ImpactSurface>();
            SetImpactSurface(wallSurface, ImpactSurfaceType.Wall, 0.75f);
        }

        private static void CreateRack(Transform parent, Material rackMaterial)
        {
            CreatePrimitive(PrimitiveType.Cube, "Base", parent, new Vector3(0f, 0.08f, 0f), Quaternion.identity, new Vector3(0.55f, 0.16f, 0.55f), rackMaterial, null);
            CreatePrimitive(PrimitiveType.Cube, "Stem", parent, new Vector3(0f, 0.26f, 0f), Quaternion.identity, new Vector3(0.12f, 0.36f, 0.12f), rackMaterial, null);
            CreatePrimitive(PrimitiveType.Cube, "Top", parent, new Vector3(0f, 0.46f, 0f), Quaternion.identity, new Vector3(0.42f, 0.08f, 0.42f), rackMaterial, null);
        }

        private static TrickShotZone CreateTrickShotZone(Transform parent, Material zoneMaterial)
        {
            var zone = CreatePrimitive(PrimitiveType.Cylinder, "TrickShotZone", parent, new Vector3(-3.2f, 0.02f, -2.2f), Quaternion.identity, new Vector3(1.25f, 0.02f, 1.25f), zoneMaterial, null);
            Object.DestroyImmediate(zone.GetComponent<CapsuleCollider>());

            var trigger = zone.AddComponent<CapsuleCollider>();
            trigger.direction = 1;
            trigger.radius = 1.25f;
            trigger.height = 2.4f;
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);

            var trickZone = zone.AddComponent<TrickShotZone>();
            var serialized = new SerializedObject(trickZone);
            serialized.FindProperty("zoneRenderer").objectReferenceValue = zone.GetComponent<Renderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return trickZone;
        }

        private static (Transform Target, HoopScoreTrigger ScoreTrigger, HoopMover Mover) CreateHoop(Transform parent, Material boardMaterial, Material rimMaterial, Material poleMaterial, PhysicsMaterial rimPhysics, PhysicsMaterial boardPhysics)
        {
            var hoopRoot = CreateChild(parent, "HoopRig");
            hoopRoot.position = new Vector3(0f, 0f, 7.5f);

            var mover = hoopRoot.gameObject.AddComponent<HoopMover>();

            CreatePrimitive(PrimitiveType.Cube, "Pole", hoopRoot, new Vector3(0f, 1.8f, 0f), Quaternion.identity, new Vector3(0.24f, 3.6f, 0.24f), poleMaterial, null);
            CreatePrimitive(PrimitiveType.Cube, "Arm", hoopRoot, new Vector3(0f, 3.6f, -0.55f), Quaternion.identity, new Vector3(0.16f, 0.16f, 1.1f), poleMaterial, null);

            var backboard = CreatePrimitive(PrimitiveType.Cube, "Backboard", hoopRoot, new Vector3(0f, 3.55f, -1.05f), Quaternion.identity, new Vector3(1.9f, 1.05f, 0.08f), boardMaterial, boardPhysics);
            var backboardSurface = backboard.AddComponent<ImpactSurface>();
            SetImpactSurface(backboardSurface, ImpactSurfaceType.Backboard, 1f);

            var rimCenter = CreateChild(hoopRoot, "RimCenter");
            rimCenter.localPosition = new Vector3(0f, 3.05f, -0.62f);

            const float rimRadius = 0.225f;
            const int rimSegments = 14;
            for (var i = 0; i < rimSegments; i++)
            {
                var angle = (Mathf.PI * 2f * i) / rimSegments;
                var position = new Vector3(Mathf.Cos(angle) * rimRadius, 0f, Mathf.Sin(angle) * rimRadius);
                var rotation = Quaternion.Euler(0f, -Mathf.Rad2Deg * angle, 0f);
                var segment = CreatePrimitive(
                    PrimitiveType.Cube,
                    $"RimSegment_{i:D2}",
                    rimCenter,
                    position,
                    rotation,
                    new Vector3(0.12f, 0.025f, 0.05f),
                    rimMaterial,
                    rimPhysics);

                var rimSurface = segment.AddComponent<ImpactSurface>();
                SetImpactSurface(rimSurface, ImpactSurfaceType.Rim, 1.4f);
            }

            var scoreTriggerObject = new GameObject("ScoreTrigger");
            scoreTriggerObject.transform.SetParent(rimCenter, false);
            scoreTriggerObject.transform.localPosition = new Vector3(0f, -0.06f, 0f);

            var scoreCollider = scoreTriggerObject.AddComponent<CapsuleCollider>();
            scoreCollider.direction = 1;
            scoreCollider.radius = 0.19f;
            scoreCollider.height = 0.55f;
            scoreCollider.isTrigger = true;

            var scoreBurst = CreateScoreBurst(rimCenter);
            var scoreTrigger = scoreTriggerObject.AddComponent<HoopScoreTrigger>();
            var serializedScore = new SerializedObject(scoreTrigger);
            serializedScore.FindProperty("rimCenter").objectReferenceValue = rimCenter;
            serializedScore.FindProperty("scoreBurst").objectReferenceValue = scoreBurst;
            serializedScore.ApplyModifiedPropertiesWithoutUndo();

            return (rimCenter, scoreTrigger, mover);
        }

        private static ParticleSystem CreateScoreBurst(Transform parent)
        {
            var particleObject = new GameObject("ScoreBurst");
            particleObject.transform.SetParent(parent, false);
            particleObject.transform.localPosition = Vector3.zero;

            var particleSystem = particleObject.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.startColor = new Color(1f, 0.75f, 0.15f, 1f);
            main.gravityModifier = 0.2f;
            main.maxParticles = 96;

            var emission = particleSystem.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

            var shape = particleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.05f;

            var colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.92f, 0.28f), 0f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.18f), 0.45f),
                    new GradientColorKey(new Color(1f, 0.2f, 0.1f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, 0.4f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            return particleSystem;
        }

        private static Basketball CreateBall(Transform parent, Material ballMaterial, PhysicsMaterial ballPhysics, Transform spawnPoint)
        {
            var ball = CreatePrimitive(PrimitiveType.Sphere, "Basketball", parent, spawnPoint.position, Quaternion.identity, Vector3.one * 0.24f, ballMaterial, ballPhysics);
            var rigidbody = ball.GetComponent<Rigidbody>();
            if (rigidbody == null)
            {
                rigidbody = ball.AddComponent<Rigidbody>();
            }

            rigidbody.mass = 0.62f;
            rigidbody.linearDamping = 0.02f;
            rigidbody.angularDamping = 0.06f;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var basketball = ball.AddComponent<Basketball>();
            var serialized = new SerializedObject(basketball);
            serialized.FindProperty("rigidbodyReference").objectReferenceValue = rigidbody;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ball.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            return basketball;
        }

        private static BallRespawnController CreateRespawnController(Transform parent, Basketball ball, Transform spawnPoint)
        {
            var respawnObject = new GameObject("BallRespawnController");
            respawnObject.transform.SetParent(parent, false);
            var controller = respawnObject.AddComponent<BallRespawnController>();

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("ball").objectReferenceValue = ball;
            serialized.FindProperty("respawnPoint").objectReferenceValue = spawnPoint;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static GameSessionController CreateGameSession(Transform parent, HoopScoreTrigger scoreTrigger, BallRespawnController respawnController, HoopMover mover)
        {
            var sessionObject = new GameObject("GameSession");
            sessionObject.transform.SetParent(parent, false);
            var controller = sessionObject.AddComponent<GameSessionController>();

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("scoreTrigger").objectReferenceValue = scoreTrigger;
            serialized.FindProperty("ballRespawnController").objectReferenceValue = respawnController;
            serialized.FindProperty("hoopMover").objectReferenceValue = mover;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static ArcShotForceCalculator CreateShotCalculator(Transform parent, Transform target)
        {
            var calculatorObject = new GameObject("ArcShotCalculator");
            calculatorObject.transform.SetParent(parent, false);
            var calculator = calculatorObject.AddComponent<ArcShotForceCalculator>();

            var serialized = new SerializedObject(calculator);
            serialized.FindProperty("primaryTarget").objectReferenceValue = target;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return calculator;
        }

        private static (CameraRigEffects CameraEffects, PlayerBallController BallController) CreatePlayerRig(Transform parent, ArcShotForceCalculator shotCalculator, TrickShotZone trickShotZone, BallRespawnController respawnController)
        {
            var player = new GameObject("Player");
            player.transform.SetParent(parent, false);
            player.transform.position = new Vector3(0f, 0f, 0.35f);

            var characterController = player.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.35f;
            characterController.center = new Vector3(0f, 0.9f, 0f);
            characterController.skinWidth = 0.05f;

            var cameraPivot = CreateChild(player.transform, "CameraPivot");
            cameraPivot.localPosition = new Vector3(0f, 1.55f, 0f);

            var cameraObject = new GameObject("MainCamera");
            cameraObject.transform.SetParent(cameraPivot, false);
            cameraObject.transform.localPosition = Vector3.zero;
            cameraObject.transform.localRotation = Quaternion.identity;

            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.09f, 0.1f, 0.12f);
            camera.fieldOfView = 72f;

            cameraObject.AddComponent<AudioListener>();
            var cameraEffects = cameraObject.AddComponent<CameraRigEffects>();

            var holdAnchor = CreateChild(cameraObject.transform, "HoldAnchor");
            holdAnchor.localPosition = new Vector3(0.22f, -0.18f, 0.52f);

            var lookController = player.AddComponent<PlayerLookController>();
            var serializedLook = new SerializedObject(lookController);
            serializedLook.FindProperty("yawRoot").objectReferenceValue = player.transform;
            serializedLook.FindProperty("pitchRoot").objectReferenceValue = cameraPivot;
            serializedLook.ApplyModifiedPropertiesWithoutUndo();

            var movementController = player.AddComponent<PlayerMovementController>();
            var serializedMovement = new SerializedObject(movementController);
            serializedMovement.FindProperty("characterController").objectReferenceValue = characterController;
            serializedMovement.FindProperty("moveReference").objectReferenceValue = player.transform;
            serializedMovement.FindProperty("cameraRigEffects").objectReferenceValue = cameraEffects;
            serializedMovement.ApplyModifiedPropertiesWithoutUndo();

            var ballController = player.AddComponent<PlayerBallController>();
            var serializedBallController = new SerializedObject(ballController);
            serializedBallController.FindProperty("aimCamera").objectReferenceValue = camera;
            serializedBallController.FindProperty("holdAnchor").objectReferenceValue = holdAnchor;
            serializedBallController.FindProperty("shotForceCalculator").objectReferenceValue = shotCalculator;
            serializedBallController.FindProperty("trickShotZone").objectReferenceValue = trickShotZone;
            serializedBallController.FindProperty("cameraRigEffects").objectReferenceValue = cameraEffects;
            serializedBallController.FindProperty("ballRespawnController").objectReferenceValue = respawnController;
            serializedBallController.ApplyModifiedPropertiesWithoutUndo();

            return (cameraEffects, ballController);
        }

        private static FeedbackDirector CreateFeedbackDirector(Transform parent, Basketball ball, GameSessionController session, CameraRigEffects cameraEffects)
        {
            var feedbackObject = new GameObject("FeedbackDirector");
            feedbackObject.transform.SetParent(parent, false);

            var primarySource = feedbackObject.AddComponent<AudioSource>();
            var impactSource = feedbackObject.AddComponent<AudioSource>();
            var crowdSource = feedbackObject.AddComponent<AudioSource>();

            ConfigureAudioSource(primarySource);
            ConfigureAudioSource(impactSource);
            ConfigureAudioSource(crowdSource);
            crowdSource.volume = 0.85f;

            var feedback = feedbackObject.AddComponent<FeedbackDirector>();
            var serialized = new SerializedObject(feedback);
            serialized.FindProperty("basketball").objectReferenceValue = ball;
            serialized.FindProperty("gameSession").objectReferenceValue = session;
            serialized.FindProperty("cameraRigEffects").objectReferenceValue = cameraEffects;
            serialized.FindProperty("primarySource").objectReferenceValue = primarySource;
            serialized.FindProperty("impactSource").objectReferenceValue = impactSource;
            serialized.FindProperty("crowdSource").objectReferenceValue = crowdSource;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return feedback;
        }

        private static HudPresenter CreateHud(Transform parent, Font font, Sprite sprite, GameSessionController session, PlayerBallController playerBallController, TrickShotZone trickShotZone)
        {
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.6f;

            var scorePanel = CreateImage("ScorePanel", canvasObject.transform, sprite, new Color(0f, 0f, 0f, 0.2f), new Vector2(0.03f, 0.8f), new Vector2(0.19f, 0.96f));
            var scoreText = CreateText("ScoreText", scorePanel.transform, font, 46, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 0f), new Vector2(1f, 1f));

            var timerText = CreateText("TimerText", canvasObject.transform, font, 52, TextAnchor.UpperCenter, Color.white, new Vector2(0.38f, 0.91f), new Vector2(0.62f, 0.99f));
            var heatText = CreateText("HeatText", canvasObject.transform, font, 26, TextAnchor.UpperRight, new Color(1f, 0.75f, 0.24f), new Vector2(0.72f, 0.9f), new Vector2(0.95f, 0.97f));
            var streakText = CreateText("StreakText", canvasObject.transform, font, 24, TextAnchor.UpperLeft, Color.white, new Vector2(0.04f, 0.74f), new Vector2(0.32f, 0.8f));
            var bannerText = CreateText("BannerText", canvasObject.transform, font, 30, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.3f), new Vector2(0.23f, 0.79f), new Vector2(0.77f, 0.86f));
            var promptText = CreateText("PromptText", canvasObject.transform, font, 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.92f), new Vector2(0.22f, 0.11f), new Vector2(0.78f, 0.17f));
            CreateText("Crosshair", canvasObject.transform, font, 34, TextAnchor.MiddleCenter, Color.white, new Vector2(0.48f, 0.48f), new Vector2(0.52f, 0.52f), "+");

            var chargeBackground = CreateImage("ChargeBackground", canvasObject.transform, sprite, new Color(0f, 0f, 0f, 0.28f), new Vector2(0.36f, 0.055f), new Vector2(0.64f, 0.082f));
            var chargeFill = CreateImage("ChargeFill", chargeBackground.transform, sprite, new Color(1f, 0.72f, 0.2f, 1f), new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.82f));
            chargeFill.type = Image.Type.Filled;
            chargeFill.fillMethod = Image.FillMethod.Horizontal;
            chargeFill.fillOrigin = 0;
            chargeFill.fillAmount = 0f;

            var hud = canvasObject.AddComponent<HudPresenter>();
            var serialized = new SerializedObject(hud);
            serialized.FindProperty("gameSession").objectReferenceValue = session;
            serialized.FindProperty("playerBallController").objectReferenceValue = playerBallController;
            serialized.FindProperty("trickShotZone").objectReferenceValue = trickShotZone;
            serialized.FindProperty("scoreText").objectReferenceValue = scoreText;
            serialized.FindProperty("timerText").objectReferenceValue = timerText;
            serialized.FindProperty("bannerText").objectReferenceValue = bannerText;
            serialized.FindProperty("promptText").objectReferenceValue = promptText;
            serialized.FindProperty("streakText").objectReferenceValue = streakText;
            serialized.FindProperty("heatText").objectReferenceValue = heatText;
            serialized.FindProperty("chargeFill").objectReferenceValue = chargeFill;
            serialized.FindProperty("scorePunchTarget").objectReferenceValue = scorePanel.rectTransform;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        private static void ConfigureAudioSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
        }

        private static GameObject CreatePrimitive(PrimitiveType primitiveType, string name, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material, PhysicsMaterial physicMaterial)
        {
            var gameObject = GameObject.CreatePrimitive(primitiveType);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = localRotation;
            gameObject.transform.localScale = localScale;

            var renderer = gameObject.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            var collider = gameObject.GetComponent<Collider>();
            if (collider != null && physicMaterial != null)
            {
                collider.sharedMaterial = physicMaterial;
            }

            return gameObject;
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Material CreateMaterial(string assetPath, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static PhysicsMaterial CreatePhysicMaterial(string assetPath, float dynamicFriction, float staticFriction, float bounciness, PhysicsMaterialCombine frictionCombine, PhysicsMaterialCombine bounceCombine)
        {
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(assetPath);
            if (material == null)
            {
                material = new PhysicsMaterial(Path.GetFileNameWithoutExtension(assetPath));
                AssetDatabase.CreateAsset(material, assetPath);
            }

            material.dynamicFriction = dynamicFriction;
            material.staticFriction = staticFriction;
            material.bounciness = bounciness;
            material.frictionCombine = frictionCombine;
            material.bounceCombine = bounceCombine;

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetImpactSurface(ImpactSurface surface, ImpactSurfaceType surfaceType, float feedbackMultiplier)
        {
            var serialized = new SerializedObject(surface);
            serialized.FindProperty("<SurfaceType>k__BackingField").enumValueIndex = (int)surfaceType;
            serialized.FindProperty("<FeedbackMultiplier>k__BackingField").floatValue = feedbackMultiplier;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);

            var rectTransform = imageObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            var image = imageObject.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        private static Text CreateText(string name, Transform parent, Font font, int fontSize, TextAnchor alignment, Color color, Vector2 anchorMin, Vector2 anchorMax, string text = "")
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
            textObject.transform.SetParent(parent, false);

            var rectTransform = textObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            var textComponent = textObject.GetComponent<Text>();
            textComponent.font = font;
            textComponent.text = text;
            textComponent.fontSize = fontSize;
            textComponent.alignment = alignment;
            textComponent.color = color;
            textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            textComponent.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = textObject.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.55f);
            outline.effectDistance = new Vector2(2f, -2f);

            return textComponent;
        }

        private static void EnsureFolders()
        {
            EnsureFolder(GeneratedRoot);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PhysicsFolder);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            var parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            var folderName = Path.GetFileName(assetPath);
            AssetDatabase.CreateFolder(parent ?? "Assets", folderName);
        }

        private static string AssetPath(string folderPath, string fileName)
        {
            return $"{folderPath}/{fileName}";
        }
    }
}
