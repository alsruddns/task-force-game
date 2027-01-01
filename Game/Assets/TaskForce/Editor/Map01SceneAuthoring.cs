using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Editor
{
    public static class Map01SceneAuthoring
    {
        private const string Root = "Assets/TaskForce";
        private const string LayoutPath = Root + "/Data/Map01Layout.asset";
        private const string SettingsPath = Root + "/Data/Map01Settings.asset";
        private const string NavMeshPath = Root + "/Data/Map01NavMesh.asset";
        private const string ScenePath = Root + "/Scenes/Map01.unity";
        internal const string OverviewName = "Map01 | 6 x 6 sectors";

        public static void BuildMovementDiagnosticsWindows() =>
            BuildPreview("Builds/TFCORE18B/TaskForce.exe", ScenePath, Map01FloorAuthoring.ScenePath);

        public static void BuildInternalQaWindows() =>
            BuildInternalQaWindows("Builds/TFCORE18A/TaskForce.exe", "Task Force Game QA");

        public static void BuildRosterLegibilityWindows() =>
            BuildInternalQaWindows("Builds/TFCORE18D/TaskForce.exe", "Task Force Game QA 18D");

        public static void BuildCameraHelpLayoutWindows() =>
            BuildInternalQaWindows("Builds/TFCORE18E/TaskForce.exe", "Task Force Game QA 18E");

        public static void BuildPerformanceQaWindows() => BuildPerformanceQaWindows("TFCORE21C", "Task Force Game QA 21C");

        public static void BuildRegressionQaWindows() => BuildPerformanceQaWindows("TFCORE22A", "Task Force Game QA 22A");

        public static void BuildMorningQaWindows() => BuildPackagedQaWindows("TFCORE24A", "Task Force Game QA 24A",
            "01-Play.cmd", "02-Play-Record.cmd");

        public static void BuildCurrentQaWindows() => BuildPackagedQaWindows("TFCORE25C", "Task Force Game QA 25C",
            "01-Play.cmd", "02-Play-Record.cmd", "03-Review-Recording.cmd", "Show-Map01QaRecording.ps1");

        public static void BuildFrameCadenceQaWindows() => BuildPackagedQaWindows("TFCORE27C", "Task Force Game QA 27C",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildPopulationTimingQaWindows() => BuildPackagedQaWindows("TFCORE28D", "Task Force Game QA 28D",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildSameFloorJumpQaWindows() => BuildPackagedQaWindows("TFCORE29E", "Task Force Game QA 29E",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildEnvironmentQaWindows() => BuildPackagedQaWindows("TFCORE32C", "Task Force Game QA 32C",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");


        public static void BuildQa37AWindows() => BuildPackagedQaWindows("TFQA37A", "Task Force Game QA 37A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa39AWindows() => BuildPackagedQaWindows("TFQA39A", "Task Force Game QA 39A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa41AWindows() => BuildPackagedQaWindows("TFQA41A", "Task Force Game QA 41A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa41CWindows() => BuildPackagedQaWindows("TFQA41C", "Task Force Game QA 41C",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa43AWindows() => BuildPackagedQaWindows("TFQA43A", "Task Force Game QA 43A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "../TFCORE25C/Show-Map01QaRecording.ps1");
        public static void BuildQa43FWindows() => BuildPackagedQaWindows("TFQA43F", "Task Force Game QA 43F",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa44GWindows() => BuildPackagedQaWindows("TFQA44G", "Task Force Game QA 44G",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa45HWindows() => BuildPackagedQaWindows("TFQA45H", "Task Force Game QA 45H",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa46FWindows() => BuildPackagedQaWindows("TFQA46F", "Task Force Game QA 46F",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1");

        public static void BuildQa48DWindows() => BuildPackagedQaWindows("TFQA48D", "Task Force Game QA 48D",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa49GWindows() => BuildPackagedQaWindows("TFQA49G", "Task Force Game QA 49G",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa50FWindows() => BuildPackagedQaWindows("TFQA50F", "Task Force Game QA 50F",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa51GWindows() => BuildPackagedQaWindows("TFQA51G", "Task Force Game QA 51G",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa52EWindows() => BuildPackagedQaWindows("TFQA52E", "Task Force Game QA 52E",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa53FWindows() => BuildPackagedQaWindows("TFQA53F", "Task Force Game QA 53F",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa54FWindows() => BuildPackagedQaWindows("TFQA54F", "Task Force Game QA 54F",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa55EWindows() => BuildPackagedQaWindows("TFQA55E", "Task Force Game QA 55E",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa56EWindows() => BuildPackagedQaWindows("TFQA56E", "Task Force Game QA 56E",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa57EWindows() => BuildPackagedQaWindows("TFQA57E", "Task Force Game QA 57E",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa60HWindows() => BuildPackagedQaWindows("TFQA60H", "Task Force Game QA 60H",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa62BWindows() => BuildPackagedQaWindows("TFQA62B", "Task Force Game QA 62B",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa63AWindows() => BuildPackagedQaWindows("TFQA63A", "Task Force Game QA 63A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa65AWindows() => BuildPackagedQaWindows("TFQA65A", "Task Force Game QA 65A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa66EWindows() => BuildPackagedQaWindows("TFQA66E", "Task Force Game QA 66E",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa70CWindows() => BuildPackagedQaWindows("TFQA70C", "Task Force Game QA 70C",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildQa74AWindows() => BuildPackagedQaWindows("TFQA74A", "Task Force Game QA 74A",
            "01-일반 실행.cmd", "02-성능 기록 실행.cmd", "03-기록 검토.cmd", "04-QA 9병과 선택.cmd",
            "../TFCORE25C/Show-Map01QaRecording.ps1", "../../../AGENTS.md");

        public static void BuildIntegratedRosterWindows()
        {
            string folder = Environment.GetEnvironmentVariable("TF_ROSTER_BUILD_FOLDER");
            if (string.IsNullOrWhiteSpace(folder) || !System.IO.Path.IsPathRooted(folder) || System.IO.Directory.Exists(folder))
                throw new InvalidOperationException("Set TF_ROSTER_BUILD_FOLDER to a new absolute output directory.");
            string productName = "Task Force QA " + new System.IO.DirectoryInfo(folder).Name;
            BuildInternalQaWindows(System.IO.Path.Combine(folder, "TaskForce.exe"), productName,
                new[] { "TF_MAP01_ROSTER_BUILD" });
        }

        public static void BuildQa16Windows()
        {
            const string buildFolder = "TFQA16";
            string output = System.IO.Path.Combine("Builds", buildFolder);
            if (System.IO.Directory.Exists(output))
                throw new InvalidOperationException("The QA16 output directory already exists: " + output);

            BuildPackagedQaWindows(buildFolder, "Task Force Game QA16 Training",
                "../TFQA74A/01-일반 실행.cmd", "../TFQA74A/04-QA 9병과 선택.cmd", "05-QA 16병과 훈련.cmd");
        }

        private static void BuildPackagedQaWindows(string buildFolder, string productName, params string[] additionalFiles)
        {
            string source = System.IO.Path.Combine(Application.dataPath, "..", "..", "Docs", "QA", buildFolder);
            string output = System.IO.Path.Combine("Builds", buildFolder);
            var launchFiles = new[] { "README.md" }.Concat(additionalFiles).ToArray();
            foreach (string file in launchFiles)
                if (!System.IO.File.Exists(System.IO.Path.Combine(source, file)))
                    throw new System.IO.FileNotFoundException("Missing QA launch file.", System.IO.Path.Combine(source, file));

            BuildPerformanceQaWindows(buildFolder, productName);
            foreach (string file in launchFiles)
                System.IO.File.Copy(System.IO.Path.Combine(source, file), System.IO.Path.Combine(output, System.IO.Path.GetFileName(file)));
        }

        private static void BuildPerformanceQaWindows(string buildFolder, string productName)
        {
            string output = $"Builds/{buildFolder}/TaskForce.exe";
            if (System.IO.File.Exists(output))
                throw new InvalidOperationException("The Windows QA build already exists: " + output);

            bool frameTiming = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats = true;
                BuildInternalQaWindows(output, productName, new[] { "TF_INTERNAL_QA" });
            }
            finally { PlayerSettings.enableFrameTimingStats = frameTiming; }
        }

        public static void BuildCameraResumeWindows() =>
            BuildInternalQaWindows("Builds/TFCORE20A/TaskForce.exe", "Task Force Game QA 20A");

        private static void BuildInternalQaWindows(string output, string productName, string[] defines = null)
        {
            // A separate Windows product name gives this player its own local profiles, settings and saves.
            string originalProduct = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = productName;
                BuildPreview(output, ScenePath, extraDefines: defines);
            }
            finally
            {
                PlayerSettings.productName = originalProduct;
            }
        }

        public static void BuildRosterAllocationsWindows() =>
            BuildPreview("Builds/TFCORE16B/TaskForce.exe", ScenePath);

        public static void BuildRealTimeValidationWindows() =>
            BuildPreview("Builds/TFCORE16A/TaskForce.exe", ScenePath, options: BuildOptions.Development);

        public static void BuildRealTimeTimerDiagnosticWindows()
        {
            const string scratch = "Assets/TFCORE20D-Diagnostic.unity";
            const string output = "Builds/TFCORE20D/TimerDiagnostic.exe";
            if (System.IO.File.Exists(scratch) || System.IO.File.Exists(output))
                throw new InvalidOperationException("The timer diagnostic scene or build already exists.");
            string product = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = "Task Force Timer Diagnostic 20D";
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                var fixture = new GameObject("Timer diagnostic").AddComponent<RealTimeEvacuationDiagnostic>();
                fixture.Configure(AssetDatabase.LoadAssetAtPath<Map01Layout>(LayoutPath));
                if (!EditorSceneManager.SaveScene(scene, scratch))
                    throw new InvalidOperationException("Could not save the isolated timer diagnostic scene.");
                BuildPreview(output, scratch, options: BuildOptions.Development);
            }
            finally
            {
                PlayerSettings.productName = product;
                if (System.IO.File.Exists(scratch)) AssetDatabase.DeleteAsset(scratch);
            }
        }
        public static void BuildCameraSceneWindows() => BuildPreview("Builds/TFCORE15D/TaskForce.exe", ScenePath);
        public static void BuildGraphicsWindows() => BuildPreview("Builds/TFCORE15C/TaskForce.exe", ScenePath);
        public static void BuildEquipmentAppearanceWindows() => BuildPreview("Builds/TFCORE15B/TaskForce.exe", ScenePath);
        public static void BuildPerformanceWindows() =>
            BuildPreview("Builds/TFCORE15A/TaskForce.exe", ScenePath, options: BuildOptions.Development);
        public static void BuildContextHelpWindows() => BuildPreview("Builds/TFCORE14E/TaskForce.exe", ScenePath);
        public static void BuildShortcutsWindows() => BuildPreview("Builds/TFCORE14D/TaskForce.exe", ScenePath);
        public static void BuildPlacementToolsWindows()
        {
            Map01PlacementAudit.Run();
            BuildPreview("Builds/TFCORE14C/TaskForce.exe", ScenePath);
        }
        public static void BuildAccountProfileWindows() => BuildPreview("Builds/TFCORE14B/TaskForce.exe", ScenePath);
        public static void BuildMissionDialogueWindows() => BuildPreview("Builds/TFCORE14A/TaskForce.exe", ScenePath);
        public static void BuildOperationReturnWindows() => BuildPreview("Builds/TFCORE13D/TaskForce.exe", ScenePath);
        public static void BuildSupplySupportWindows() => BuildPreview("Builds/TFCORE13C/TaskForce.exe", ScenePath);
        public static void BuildEnvironmentKitWindows() => BuildPreview("Builds/TFCORE13B/TaskForce.exe", ScenePath);
        public static void BuildEncyclopediaWindows() => BuildPreview("Builds/TFCORE13A/TaskForce.exe", ScenePath);
        public static void BuildPassageWindows() => BuildPreview("Builds/TFCORE12C/TaskForce.exe", ScenePath);
        public static void BuildInstallationResumeWindows() => BuildPreview("Builds/TFCORE12B/TaskForce.exe", ScenePath);
        public static void BuildReadinessWindows() => BuildPreview("Builds/TFCORE12A/TaskForce.exe", ScenePath);
        public static void BuildAlertsWindows() => BuildPreview("Builds/TFCORE11C/TaskForce.exe", ScenePath);
        public static void BuildDisplayOptionsWindows() => BuildPreview("Builds/TFCORE11B/TaskForce.exe", ScenePath);

        public static void BuildSideObjectivesWindows() => BuildPreview("Builds/TFCORE11A/TaskForce.exe", ScenePath);

        public static void BuildAutoMedicineWindows() => BuildPreview("Builds/TFCORE10D/TaskForce.exe", ScenePath);

        public static void BuildGrowthPresetWindows() => BuildPreview("Builds/TFCORE10C/TaskForce.exe", ScenePath);

        public static void BuildRosterWindows() => BuildPreview("Builds/TFCORE10B/TaskForce.exe", ScenePath);

        public static void BuildDifficultyWindows() => BuildPreview("Builds/TFCORE10A/TaskForce.exe", ScenePath);

        public static void BuildEngineerBalanceWindows() => BuildPreview("Builds/TFCORE09D/TaskForce.exe", ScenePath);

        public static void BuildReconBalanceWindows() =>
            BuildPreview("Builds/TFCORE09C/TaskForce.exe", ScenePath, Map01FloorAuthoring.ScenePath);

        public static void BuildMedicBalanceWindows() => BuildPreview("Builds/TFCORE09B/TaskForce.exe", ScenePath);

        public static void BuildClassBalanceWindows() => BuildPreview("Builds/TFCORE09A/TaskForce.exe", ScenePath);

        public static void BuildSaveWindows() => BuildPreview("Builds/TFCORE08C/TaskForce.exe", ScenePath);

        public static void BuildResumeWindows() => BuildPreview("Builds/TFCORE08B3/TaskForce.exe", ScenePath);

        public static void BuildWorldCheckpointWindows() => BuildPreview("Builds/TFCORE08B2/TaskForce.exe", ScenePath);

        public static void BuildSquadCheckpointWindows() => BuildPreview("Builds/TFCORE08B1/TaskForce.exe", ScenePath);

        public static void BuildCheckpointWindows() => BuildPreview("Builds/TFCORE08A/TaskForce.exe", ScenePath);

        public static void BuildStatisticsWindows() => BuildPreview("Builds/TFCORE07C/TaskForce.exe", ScenePath);

        public static void BuildSettlementWindows() => BuildPreview("Builds/TFCORE07B/TaskForce.exe", ScenePath);

        public static void BuildEvacuationWindows() => BuildPreview("Builds/TFCORE07A/TaskForce.exe", ScenePath);

        public static void BuildRoamingWindows() => BuildPreview("Builds/TFCORE06C/TaskForce.exe", ScenePath);

        public static void BuildSurvivalWavesWindows() => BuildPreview("Builds/TFCORE06B/TaskForce.exe", ScenePath);

        [MenuItem("Task Force/Create Map01 blockout")]
        public static void Create()
        {
            foreach (string path in new[] { ScenePath, LayoutPath, SettingsPath, NavMeshPath })
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                    throw new InvalidOperationException("Map01 already exists. Edit the existing scene and assets.");

            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/Phase1Rts.unity");
            if (!EditorSceneManager.SaveScene(scene, ScenePath, true))
                throw new InvalidOperationException("Could not copy the training scene.");
            scene = EditorSceneManager.OpenScene(ScenePath);
            Object.DestroyImmediate(GameObject.Find("Test Map"));

            var layout = ScriptableObject.CreateInstance<Map01Layout>();
            AssetDatabase.CreateAsset(layout, LayoutPath);
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(Root + "/Data/Phase1Settings.asset"));
            settings.name = "Map01Settings";
            settings.MovementSettings.speed = layout.WalkMetersPerSecond;
            settings.CameraSettings.pitch = 55;
            settings.CameraSettings.distance = 470;
            settings.CameraSettings.minPitch = 8;
            settings.CameraSettings.panSpeed = 135;
            settings.CameraSettings.zoomStep = 12;
            settings.CameraSettings.zoomSpeed = 240;
            settings.CameraSettings.minZoom = 12;
            settings.CameraSettings.maxZoom = 275;
            settings.CameraSettings.initialZoom = 17;
            settings.CameraSettings.initialFocus = new Vector2(layout.formationStart.x, layout.formationStart.z + 9);
            settings.CameraSettings.minFocus = layout.playableBounds.min;
            settings.CameraSettings.maxFocus = layout.playableBounds.max;
            settings.combat.count = 0;
            settings.supplies.treatment.healthRestored = 200;
            settings.supplies.cratePositions = new[] { layout.formationStart + new Vector3(-3, 0, 2) };
            settings.supplies.cureCratePositions = new[] { layout.formationStart + new Vector3(3, 0, 2) };
            settings.supplies.equipment = new[]
            {
                new SupplySettings.EquipmentPlacement { equipmentId = "armor.light", position = layout.formationStart + new Vector3(-3, 0, 8) },
                new SupplySettings.EquipmentPlacement { equipmentId = "armor.reinforced", position = layout.formationStart + new Vector3(3, 0, 8) },
                new SupplySettings.EquipmentPlacement { equipmentId = "ammo.box", position = layout.formationStart + new Vector3(-5, 0, -1) },
                new SupplySettings.EquipmentPlacement { equipmentId = "ammo.box", position = layout.formationStart + new Vector3(5, 0, -1) },
                new SupplySettings.EquipmentPlacement { equipmentId = "ammo.common", quantity = 20, position = layout.formationStart + new Vector3(-3, 0, -7) }
            };
            settings.waveDemo.spawnPoints = Array.Empty<Vector3>();
            settings.survival.rescuePoints = Array.Empty<Vector3>();
            AssetDatabase.CreateAsset(settings, SettingsPath);

            var command = Object.FindFirstObjectByType<UnitCommand>();
            SetReference(command, "settings", settings);
            SetReference(command, "mapPreview", layout);
            SetReference(command, "environmentSun", GameObject.Find("Sun")?.GetComponent<Light>());
            SetReference(Object.FindFirstObjectByType<RtsInputController>(), "settings", settings);
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            SetReference(camera, "settings", settings);
            camera.ViewCamera.farClipPlane = 4200;
            camera.ResetCamera();

            var units = new SerializedObject(Object.FindFirstObjectByType<UnitSelection>()).FindProperty("initialUnits");
            for (int i = 0; i < units.arraySize; i++)
            {
                var unit = (SquadUnit)units.GetArrayElementAtIndex(i).objectReferenceValue;
                unit.transform.position = layout.formationStart + new Vector3((i % 2 - .5f) * 6, 0, i / 2 * 6);
                PrefabUtility.RecordPrefabInstancePropertyModifications(unit.transform);
                SetReference(unit.Navigation, "settings", settings);
            }

            var world = new GameObject(OverviewName).transform;
            CreateOverview(layout, world);
            var preview = new GameObject("Playable | Forward base and yard").transform;
            CreateBase(layout, preview);
            var surface = preview.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.layerMask = LayerMask.GetMask("Ground", "Obstacle");
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
                throw new InvalidOperationException("Map01 preview did not produce a navigation mesh.");
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);

            var probe = command.gameObject.AddComponent<Map01Probe>();
            SetReference(probe, "layout", layout);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        public static void BuildWindows() => BuildPreview("Builds/TFMAP01A/TaskForce.exe");

        internal static void BuildPreview(string output, string scenePath = ScenePath, string validationScene = null,
            BuildOptions options = BuildOptions.None, string[] extraDefines = null)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = validationScene == null ? new[] { scenePath } : new[] { scenePath, validationScene },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options,
                extraScriptingDefines = extraDefines ?? Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Map01 Windows build did not succeed: " + report.summary.result);
            Debug.Log("Map01 Windows build succeeded: " + output);
        }

        private static void CreateOverview(Map01Layout data, Transform world)
        {
            var grass = MaterialAsset("Map01 Terrain", new Color(.20f, .28f, .21f));
            var lightGrass = MaterialAsset("Map01 Terrain Light", new Color(.23f, .31f, .23f));
            var water = MaterialAsset("Map01 River", new Color(.12f, .32f, .39f));
            var road = MaterialAsset("Map01 Road", new Color(.27f, .30f, .31f));
            var deck = MaterialAsset("Map01 Bridge", new Color(.53f, .48f, .36f));
            var concrete = ExistingMaterial("Concrete");
            for (int row = 0; row < Map01Layout.SectorsPerSide; row++)
            for (int col = 0; col < Map01Layout.SectorsPerSide; col++)
            {
                var tile = data.Sector(col, row);
                Box($"Sector {col + 1}-{row + 1}", world, At(tile.center, -1),
                    new Vector3(tile.width - 1, 1, tile.height - 1), (row + col) % 2 == 0 ? grass : lightGrass);
            }

            Polyline("Main river", world, data.mainRiver, Map01Layout.MainRiverWidth, -.39f, water);
            Polyline("River branch", world, data.riverBranch, Map01Layout.BranchRiverWidth, -.36f, water);

            // Leave the two crossings open and span them with the outer bridge decks.
            float e = Map01Layout.Width * .5f - data.ringRoadInset;
            Vector2 sw = new(-e, -e), nw = new(-e, e), ne = new(e, e), se = new(e, -e);
            var west = data.outerBridges[0];
            var south = data.outerBridges[1];
            Polyline("Outer ring", world, new[] { west.to, nw, ne, se, south.to }, 24, -.27f, road);
            Polyline("Outer ring southwest", world, new[] { south.from, sw, west.from }, 24, -.27f, road);
            foreach (var crossing in data.internalBridges.Concat(data.outerBridges))
                Segment(crossing.id + " bridge", world, crossing.from, crossing.to, Map01Layout.BridgeWidth, -.13f, deck);

            foreach (var region in data.regions)
            {
                if (data.playableBounds.Contains(region.center)) continue;
                var group = new GameObject(region.id + " | schematic").transform;
                group.SetParent(world);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 center = region.center + new Vector2(i * 78 - 78, (i % 2) * 62);
                    if (i == 0 && region.id == "city-hospital")
                        CreateClinic(group, At(center, 0), concrete);
                    else if (i == 0 && region.id == "industry-logistics")
                        CreateWarehouse(group, At(center, 0), concrete);
                    else
                        Box("Massing " + (i + 1), group, At(center, 6), new Vector3(58, 12, 49), concrete);
                }
            }
        }

        // The existing terrain supplies the pedestrian floor inside the authored footprint.
        public static void AuthorHospitalClinic() => ReplaceMassing("city-hospital", "Civilian Clinic", CreateClinic);

        public static void AuthorLogisticsWarehouse() =>
            ReplaceMassing("industry-logistics", "Logistics Warehouse", CreateWarehouse);

        private static void ReplaceMassing(string region, string buildingName, Action<Transform, Vector3, Material> create)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var group = GameObject.Find(OverviewName)?.transform.Find(region + " | schematic");
            var massing = group?.Find("Massing 1");
            if (massing == null || group.Find(buildingName) != null ||
                massing.GetComponent<Collider>() != null || massing.childCount != 0 ||
                massing.localScale != new Vector3(58, 12, 49))
                throw new InvalidOperationException("Expected the original exterior mass in " + region + ".");
            create(group, massing.position - Vector3.up * 6, ExistingMaterial("Concrete"));
            Object.DestroyImmediate(massing.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("The building scene was not saved.");
        }

        private static void CreateClinic(Transform group, Vector3 center, Material material) =>
            CreateWalkableBuilding(group, center, material, "Civilian Clinic", "Clinic Passage",
                "Clinic door control", "363eb983e1874f45b892318b49dd057a");

        private static void CreateWarehouse(Transform group, Vector3 center, Material material) =>
            CreateWalkableBuilding(group, center, material, "Logistics Warehouse", "Warehouse Passage",
                "Warehouse door control", "39e6d12d63fc40fa8a8ad515ce3ac0b2", allowLegacyDefault: true);

        private static void CreateWalkableBuilding(Transform group, Vector3 center, Material material,
            string buildingName, string passageName, string controlName, string partId, bool allowLegacyDefault = false)
        {
            var building = new GameObject(buildingName).transform;
            building.SetParent(group, false);
            building.position = center;

            const float halfWidth = 29, halfDepth = 24.5f, opening = 5, height = 4;
            Vector3 south = center + Vector3.back * (halfDepth - .5f);
            Wall("North wall", building, center + Vector3.forward * (halfDepth - .5f), new Vector3(58, height, 1));
            Wall("West wall", building, center + Vector3.left * (halfWidth - .5f), new Vector3(1, height, 49));
            Wall("East wall", building, center + Vector3.right * (halfWidth - .5f), new Vector3(1, height, 49));
            float flankWidth = halfWidth - opening * .5f;
            Vector3 flank = Vector3.right * (halfWidth - flankWidth * .5f);
            Wall("Entrance west jamb", building, south - flank, new Vector3(flankWidth, height, 1));
            Wall("Entrance east jamb", building, south + flank, new Vector3(flankWidth, height, 1));

            var entry = new GameObject(passageName).transform;
            entry.SetParent(building, false);
            entry.position = south;
            var part = entry.gameObject.AddComponent<EnvironmentPart>();
            part.partId = partId;
            part.allowLegacyDefault = allowLegacyDefault;
            part.kind = EnvironmentPartKind.PassageDoor;
            part.intact = Wall("Closed passage", entry, south, new Vector3(opening + .5f, 3.5f, 1.1f));
            part.passageBlocker = part.intact.GetComponent<BoxCollider>();
            part.damaged = Box("Open door leaf", entry, south + new Vector3(-2.39f, 1.75f, 1.45f),
                new Vector3(.2f, 3.5f, 2.8f), ExistingMaterial("Roof"));

            // The jamb control stays available from both sides while the doorway itself is open.
            Box(controlName, entry, south + new Vector3(3.4f, 4.5f, 0),
                new Vector3(1.1f, 1.4f, 1.5f), ExistingMaterial("Roof"), LayerMask.NameToLayer("Obstacle"));
            part.ResetToAuthored();

            GameObject Wall(string name, Transform parent, Vector3 ground, Vector3 size)
            {
                var wall = Box(name, parent, ground + Vector3.up * (size.y * .5f), size,
                    material, LayerMask.NameToLayer("Obstacle"));
                var obstacle = wall.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = Vector3.one;
                obstacle.carving = true;
                obstacle.carveOnlyStationary = false;
                return wall;
            }
        }

        private static void CreateBase(Map01Layout data, Transform parent)
        {
            var grass = ExistingMaterial("Ground");
            var concrete = ExistingMaterial("Concrete");
            var roof = ExistingMaterial("Roof");
            var drive = MaterialAsset("Map01 Yard", new Color(.36f, .36f, .31f));
            var stripe = MaterialAsset("Map01 Gate Marking", new Color(.85f, .66f, .29f));
            int ground = LayerMask.NameToLayer("Ground");
            int obstacle = LayerMask.NameToLayer("Obstacle");
            var bounds = data.playableBounds;
            Box("Walkable ground", parent, At(bounds.center, -.2f), new Vector3(bounds.width, .4f, bounds.height), grass, ground);
            Segment("Straight 300 m calibration lane", parent, Flat(data.timingStart), Flat(data.timingEnd), 32, .025f, drive);
            Box("Courtyard", parent, data.formationStart + new Vector3(0, .018f, 25), new Vector3(150, .035f, 102), drive);

            for (int level = 0; level < data.regions[0].floors; level++)
                Box($"Forward base | Floor {level + 1} massing", parent,
                    data.formationStart + new Vector3(-83, 2.5f + 5 * level, 26),
                    new Vector3(52 - level * 4, 5, 40 - level * 4), level == 2 ? roof : concrete, obstacle);

            Box("Service shed", parent, data.formationStart + new Vector3(62, 3.5f, 38), new Vector3(34, 7, 28), roof, obstacle);
            foreach (int side in new[] { -1, 1 })
            {
                Box("Gate wall", parent, data.gate + new Vector3(side * 58, 2.5f, 0), new Vector3(82, 5, 5), concrete, obstacle);
                Box("Gate post", parent, data.gate + new Vector3(side * 19, 4.5f, 0), new Vector3(7, 9, 10), roof, obstacle);
                Box("Gate marking", parent, data.gate + new Vector3(side * 13, .05f, 6), new Vector3(2, .1f, 12), stripe);
                Box("Yard flank", parent, data.gate + new Vector3(side * 100, 2, -63), new Vector3(4, 4, 122), concrete, obstacle);
            }

            foreach (var marker in new[] { data.timingStart, data.timingEnd })
                Box("Calibration line", parent, marker + Vector3.up * .05f, new Vector3(27, .1f, 1), stripe);
        }

        private static void Polyline(string name, Transform parent, Vector2[] points, float width, float y, Material material)
        {
            for (int i = 1; i < points.Length; i++)
                Segment(name + " " + i, parent, points[i - 1], points[i], width, y, material);
        }

        private static void Segment(string name, Transform parent, Vector2 a, Vector2 b, float width, float y, Material material)
        {
            var strip = Box(name, parent, At((a + b) * .5f, y),
                new Vector3(width, .04f, Vector2.Distance(a, b) + 1f), material);
            Vector2 direction = b - a;
            strip.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg, 0);
        }

        private static Vector3 At(Vector2 point, float y) => new(point.x, y, point.y);
        private static Vector2 Flat(Vector3 point) => new(point.x, point.z);

        private static GameObject Box(string name, Transform parent, Vector3 point, Vector3 size, Material material, int layer = -1)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(point, Quaternion.identity);
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (layer < 0) Object.DestroyImmediate(box.GetComponent<Collider>());
            else box.layer = layer;
            return box;
        }

        private static Material ExistingMaterial(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Prototype/" + name + ".mat");

        private static Material MaterialAsset(string name, Color color)
        {
            var material = new Material(ExistingMaterial("Ground")) { name = name };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, Root + "/Art/Prototype/" + name + ".mat");
            return material;
        }

        private static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
