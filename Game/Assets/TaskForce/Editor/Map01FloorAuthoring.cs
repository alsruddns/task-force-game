using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Editor
{
    public static class Map01FloorAuthoring
    {
        internal const string ScenePath = Map01NavigationBaker.Root + "/Scenes/Map01Floors.unity";
        internal const string SettingsPath = Map01NavigationBaker.Root + "/Data/Map01FloorSettings.asset";
        private const string MarkerPath = Map01NavigationBaker.Root + "/Prefabs/Map01 Test Marker.prefab";

        public static void BuildWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFMAP01C/TaskForce.exe", ScenePath);
        public static void BuildCoreWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE01A/TaskForce.exe", ScenePath);
        public static void BuildInvestmentWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE01B/TaskForce.exe", ScenePath);
        public static void BuildGrowthPresetWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE01C/TaskForce.exe", ScenePath);
        public static void BuildCombatRulesWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE02A/TaskForce.exe", ScenePath);
        public static void BuildInjuryWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE02B/TaskForce.exe", ScenePath);
        public static void BuildInventoryWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE03A/TaskForce.exe", ScenePath);
        public static void BuildLogisticsWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE03B/TaskForce.exe", ScenePath);
        public static void BuildFarmingWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE03C/TaskForce.exe", ScenePath);
        public static void BuildEquipmentWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE03D/TaskForce.exe", ScenePath);
        public static void BuildSkillWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04A/TaskForce.exe", ScenePath);
        public static void BuildClassSkillWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04B/TaskForce.exe", ScenePath);
        public static void BuildRevivalWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04C/TaskForce.exe", ScenePath);
        public static void BuildMovementPickupWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04D-QA/TaskForce.exe", ScenePath);
        public static void BuildSupportSkillsWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04E/TaskForce.exe", ScenePath);
        public static void BuildCombatPassivesWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04F/TaskForce.exe", ScenePath);

        public static void BuildReconWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04G/TaskForce.exe", ScenePath);

        public static void BuildInstallationsWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04H/TaskForce.exe", ScenePath);

        public static void BuildMagazineWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04I/TaskForce.exe", ScenePath);

        public static void BuildLeaderAuraWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04J/TaskForce.exe", ScenePath);

        public static void BuildCommonTraitsWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04K/TaskForce.exe", ScenePath);

        public static void BuildSkillRegistryWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04L/TaskForce.exe", ScenePath);

        public static void BuildRoleTraitsWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04M/TaskForce.exe", ScenePath);

        public static void BuildCombatBalanceWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE04N/TaskForce.exe", ScenePath);

        public static void BuildWorldTimeWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE05A/TaskForce.exe", ScenePath);

        public static void BuildWeatherWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE05B/TaskForce.exe", ScenePath);

        public static void BuildRegionalWeatherWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE05C/TaskForce.exe", ScenePath);

        public static void BuildMonsterCatalogWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE06A/TaskForce.exe", ScenePath);

        public static void BuildWeatherRadioWindows() => Map01SceneAuthoring.BuildPreview("Builds/TFCORE05D/TaskForce.exe", ScenePath);

        [MenuItem("Task Force/Map01/Create layered preview")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("The layered preview already exists. Open it and rebake navigation.");

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var baseScene = EditorSceneManager.OpenScene(Map01NavigationBaker.ScenePath);
            if (!EditorSceneManager.SaveScene(baseScene, ScenePath, true))
                throw new InvalidOperationException("Could not copy Map01 to the layered preview.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var layout = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            var settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(
                Map01NavigationBaker.Root + "/Data/Map01Settings.asset"));
            settings.name = "Map01FloorSettings";
            settings.vision.groundFloorRange = 200;
            settings.vision.extraRangePerFloor = 50;
            settings.vision.testFlare.radius = 300;
            settings.vision.testFlare.durationSeconds = 20;
            AssetDatabase.CreateAsset(settings, SettingsPath);

            var command = Object.FindFirstObjectByType<UnitCommand>();
            var roster = Object.FindFirstObjectByType<UnitSelection>();
            Set(command, "settings", settings);
            Set(Object.FindFirstObjectByType<RtsInputController>(), "settings", settings);
            Set(Object.FindFirstObjectByType<RtsCameraController>(), "settings", settings);
            var entries = new SerializedObject(roster).FindProperty("initialUnits");
            for (int i = 0; i < entries.arraySize; i++)
                Set(((SquadUnit)entries.GetArrayElementAtIndex(i).objectReferenceValue).Navigation, "settings", settings);

            var root = new GameObject("Forward-base | Layered annex").transform;
            root.SetParent(Object.FindFirstObjectByType<NavMeshSurface>().transform, false);
            Vector3 anchor = layout.AnnexOrigin;
            var deck = Material("Roof");
            var concrete = Material("Concrete");
            var ghost = CreateGhost(deck);
            int ground = LayerMask.NameToLayer("Ground");
            int obstacle = LayerMask.NameToLayer("Obstacle");
            float level = layout.floorHeight;
            Vector3 P(float x, float y, float z) => anchor + new Vector3(x, y, z);

            Plate("F2 Deck", P(0, level, 0), 24, 34, 2, deck, true);
            Plate("F3 Deck", P(0, level * 2, 0), 24, 34, 3, deck, true);
            Incline("F1 to F2", P(-6, 0, 46), P(-6, level, 16), 1);
            Plate("F2 East connector", P(13, level, -8), 14, 8, 2, concrete);
            Plate("F2 Side passage", P(19, level, -26), 8, 43, 2, concrete);
            Plate("F2 South landing", P(9, level, -45), 28, 9, 2, concrete);
            Incline("F2 to F3", P(0, level, -45), P(0, level * 2, -16), 2);

            var roof = Box("Display roof", root, P(0, level * 2 + 2.9f, 0), new Vector3(24, .35f, 34), concrete, obstacle);
            Tag(roof, 4, false, MapExposure.Rooftop);
            roof.AddComponent<SightOccluder>();
            roof.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            // The painted wall is a visibility-only zone; the footprint is intentionally a walkable test surface.
            Box("Sight data wall", root, P(29, level * .5f, 7), new Vector3(4, level, 4), concrete, -1);
            AddZone("annex-floor1-install", -12, -17, 24, 34, 1, true, false);
            AddZone("annex-floor2-install", -10, -14, 20, 28, 2, true, false);
            AddZone("annex-floor1-reserved", 3, -4, 5, 8, 1, false, false);
            AddZone("annex-sight-wall", 27, 5, 4, 4, 1, false, true);

            var marker = new GameObject("Test Marker");
            Box("Marker visual", marker.transform, new Vector3(0, .45f, 0),
                new Vector3(layout.previewPlacementWidth, .9f, layout.previewPlacementWidth), Material("Map01 Gate Marking"), -1);
            var prefab = PrefabUtility.SaveAsPrefabAsset(marker, MarkerPath);
            Object.DestroyImmediate(marker);
            var rules = command.GetComponent<MapFloorRules>() ?? command.gameObject.AddComponent<MapFloorRules>();
            Set(rules, "layout", layout);
            Set(rules, "selection", roster);
            Set(rules, "placementMarker", prefab);

            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            Map01NavigationBaker.Bake();

            void AddZone(string id, float x, float z, float width, float depth, int floor, bool allowsPlacement, bool blocksSight)
            {
                if (layout.terrainZones.Any(existing => existing.id == id)) return;
                var zone = new Map01Layout.TerrainZone
                {
                    id = id, bounds = new Rect(anchor.x + x, anchor.z + z, width, depth), floor = floor,
                    walkable = true, allowsPlacement = allowsPlacement, blocksSight = blocksSight
                };
                layout.terrainZones = layout.terrainZones.Append(zone).ToArray();
            }

            void Tag(GameObject obj, int floor, bool transition, MapExposure exposure = MapExposure.Unknown)
            {
                var serial = new SerializedObject(obj.AddComponent<MapFloorSurface>());
                serial.FindProperty("floor").intValue = floor;
                serial.FindProperty("transition").boolValue = transition;
                serial.FindProperty("exposure").enumValueIndex = (int)exposure;
                serial.FindProperty("transparentMaterial").objectReferenceValue = ghost;
                serial.ApplyModifiedPropertiesWithoutUndo();
            }

            void Plate(string name, Vector3 top, float width, float depth, int floor, Material material, bool occludes = false)
            {
                var obj = Box(name, root, top - Vector3.up * .2f, new Vector3(width, .4f, depth), material, ground);
                Tag(obj, floor, false, occludes ? MapExposure.Indoor : MapExposure.Unknown);
                if (occludes) obj.AddComponent<SightOccluder>();
            }

            void Incline(string name, Vector3 from, Vector3 to, int lower)
            {
                Quaternion rotation = Quaternion.LookRotation(to - from, Vector3.up);
                var obj = Box(name, root, (from + to) / 2 - rotation * Vector3.up * .2f,
                    new Vector3(8, .4f, Vector3.Distance(from, to) + 1f), concrete, ground);
                obj.transform.rotation = rotation;
                Tag(obj, lower, true);
            }
        }

        private static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(
            Map01NavigationBaker.Root + "/Art/Prototype/" + name + ".mat");

        private static Material CreateGhost(Material original)
        {
            var ghost = new Material(original) { name = "Map01 Upper Floor Ghost", renderQueue = 3000 };
            ghost.SetOverrideTag("RenderType", "Transparent");
            ghost.SetFloat("_Surface", 1);
            ghost.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            ghost.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            ghost.SetFloat("_ZWrite", 0);
            ghost.SetFloat("_CastShadows", 0);
            ghost.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ghost.SetShaderPassEnabled("ShadowCaster", false);
            Color color = original.GetColor("_BaseColor");
            color.a = .23f;
            ghost.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(ghost, Map01NavigationBaker.Root + "/Art/Prototype/Map01 Upper Floor Ghost.mat");
            return ghost;
        }

        private static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, int layer)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = center;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (layer >= 0) obj.layer = layer;
            else Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
            return obj;
        }

        private static void Set(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
