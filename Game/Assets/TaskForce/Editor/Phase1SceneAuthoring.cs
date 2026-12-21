using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Editor
{
    public static class Phase1SceneAuthoring
    {
        private const string Root = "Assets/TaskForce";
        private const string ScenePath = Root + "/Scenes/Phase1Rts.unity";

        [MenuItem("Task Force/Create Phase 1 RTS Scene")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("Phase 1 scene already exists; edit its assets in the Inspector.");

            EnsureFolder(Root, "Data");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder(Root, "Art");
            string art = Root + "/Art";
            EnsureFolder(art, "Prototype");
            art += "/Prototype";

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int ground = EnsureLayer("Ground", 6);
            int obstacle = EnsureLayer("Obstacle", 7);
            int unit = EnsureLayer("Unit", 8);
            AssetDatabase.SaveAssets();

            RtsPrototypeSettings settings = ScriptableObject.CreateInstance<RtsPrototypeSettings>();
            AssetDatabase.CreateAsset(settings, Root + "/Data/Phase1Settings.asset");

            Material groundMaterial = MakeMaterial(art, "Ground", new Color(0.22f, 0.27f, 0.23f));
            Material buildingMaterial = MakeMaterial(art, "Concrete", new Color(0.38f, 0.43f, 0.45f));
            Material roofMaterial = MakeMaterial(art, "Roof", new Color(0.20f, 0.27f, 0.30f));
            Material uniform = MakeMaterial(art, "Uniform", new Color(0.30f, 0.46f, 0.26f));
            Material helmet = MakeMaterial(art, "Helmet", new Color(0.16f, 0.23f, 0.18f));
            Material gear = MakeMaterial(art, "Equipment", new Color(0.18f, 0.20f, 0.19f));
            Material ring = MakeMaterial(art, "Selection", new Color(0.20f, 0.95f, 0.68f), true);

            AssetDatabase.SaveAssets();
            settings = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(Root + "/Data/Phase1Settings.asset");
            RenderSettings.ambientLight = new Color(0.44f, 0.48f, 0.52f);

            GameObject lightObject = new("Sun");
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -38f, 0f);

            GameObject map = new("Test Map");
            GameObject floor = Primitive("Ground", map.transform, PrimitiveType.Cube,
                new Vector3(0f, -0.3f, 0f), new Vector3(64f, 0.6f, 52f), groundMaterial, ground, true);
            floor.isStatic = true;
            AddBuilding("Central barricade", map.transform, new Vector3(0f, 2.5f, 0f),
                new Vector3(6f, 5f, 13f), buildingMaterial, roofMaterial, obstacle, blocksSight: true);
            AddBuilding("North warehouse", map.transform, new Vector3(-14f, 2f, 13f),
                new Vector3(11f, 4f, 6f), buildingMaterial, roofMaterial, obstacle, blocksSight: true);
            AddBuilding("East warehouse", map.transform, new Vector3(15f, 2.7f, 14f),
                new Vector3(9f, 5.4f, 8f), buildingMaterial, roofMaterial, obstacle, blocksSight: true);
            AddBuilding("South storage", map.transform, new Vector3(12f, 1.7f, -14f),
                new Vector3(8f, 3.4f, 5f), buildingMaterial, roofMaterial, obstacle);

            NavMeshSurface surface = map.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.layerMask = LayerMask.GetMask("Ground", "Obstacle");
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, Root + "/Data/Phase1NavMesh.asset");

            GameObject controllerRoot = new("RTS Systems");
            UnitSelection selection = controllerRoot.AddComponent<UnitSelection>();
            UnitCommand command = controllerRoot.AddComponent<UnitCommand>();

            GameObject prefab = CreateSoldier(settings, uniform, helmet, gear, ring, unit, surface.agentTypeID);
            Transform squad = new GameObject("Test Squad").transform;
            Vector3[] spawnPoints =
            {
                new(-11f, 0f, -1.2f), new(-13.3f, 0f, -1.2f),
                new(-11f, 0f, 1.2f), new(-13.3f, 0f, 1.2f)
            };
            SquadUnit[] units = new SquadUnit[spawnPoints.Length];
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                GameObject soldier = (GameObject)PrefabUtility.InstantiatePrefab(prefab, squad);
                soldier.name = $"Soldier {i + 1:00}";
                soldier.transform.position = spawnPoints[i];
                units[i] = soldier.GetComponent<SquadUnit>();
                SerializedObject serialized = new(units[i]);
                serialized.FindProperty("unitId").stringValue = $"phase1-soldier-{i + 1:00}";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject selectionObject = new(selection);
            SerializedProperty entries = selectionObject.FindProperty("initialUnits");
            entries.arraySize = units.Length;
            for (int i = 0; i < units.Length; i++)
                entries.GetArrayElementAtIndex(i).objectReferenceValue = units[i];
            selectionObject.ApplyModifiedPropertiesWithoutUndo();
            References(command, ("selection", selection), ("settings", settings));

            GameObject cameraObject = new("RTS Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 120f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.14f, 0.16f);
            RtsCameraController cameraController = cameraObject.AddComponent<RtsCameraController>();
            References(cameraController, ("settings", settings), ("viewCamera", camera));
            cameraController.ResetCamera();

            SelectionBox selectionBox = CreateHud(selection, command, cameraController);
            RtsInputController input = controllerRoot.AddComponent<RtsInputController>();
            References(input, ("settings", settings),
                ("inputActions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/Data/RtsControls.inputactions")),
                ("cameraController", cameraController), ("selection", selection), ("command", command),
                ("selectionBox", selectionBox));
            SerializedObject inputObject = new(input);
            inputObject.FindProperty("selectionRayMask").intValue = LayerMask.GetMask("Ground", "Obstacle", "Unit");
            inputObject.FindProperty("movementRayMask").intValue = LayerMask.GetMask("Ground", "Obstacle");
            inputObject.FindProperty("groundMask").intValue = LayerMask.GetMask("Ground");
            inputObject.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var existing = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(existing).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Created Phase 1 RTS scene, prefabs, settings, and baked NavMesh.");
        }

        private static int EnsureLayer(string name, int slot)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0)
                return existing;

            SerializedObject tags = new(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layer = tags.FindProperty("layers").GetArrayElementAtIndex(slot);
            if (!string.IsNullOrEmpty(layer.stringValue))
                throw new InvalidOperationException($"Layer slot {slot} is already occupied by {layer.stringValue}.");
            layer.stringValue = name;
            tags.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static void References(Object target, params (string field, Object value)[] entries)
        {
            SerializedObject serialized = new(target);
            foreach (var entry in entries)
                serialized.FindProperty(entry.field).objectReferenceValue = entry.value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material MakeMaterial(string folder, string name, Color color, bool unlit = false)
        {
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP shader unavailable.");
            Material material = new(shader);
            material.name = name;
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, folder + "/" + name + ".mat");
            return material;
        }

        private static GameObject Primitive(string name, Transform parent, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material, int layer, bool collider)
        {
            GameObject gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.layer = layer;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = scale;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
                Object.DestroyImmediate(gameObject.GetComponent<Collider>());
            return gameObject;
        }

        private static void AddBuilding(string name, Transform parent, Vector3 center, Vector3 size,
            Material material, Material roof, int layer, bool blocksSight = false)
        {
            GameObject building = Primitive(name, parent, PrimitiveType.Cube, center, size, material, layer, true);
            building.isStatic = true;
            if (blocksSight) building.AddComponent<SightOccluder>();
            NavMeshModifier modifier = building.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NavMesh.GetAreaFromName("Not Walkable");
            GameObject trim = Primitive(name + " roof", parent, PrimitiveType.Cube,
                center + Vector3.up * (size.y * 0.5f + 0.08f), new Vector3(size.x + 0.15f, 0.16f, size.z + 0.15f),
                roof, layer, false);
            trim.isStatic = true;
        }

        private static GameObject CreateSoldier(RtsPrototypeSettings settings, Material uniform, Material helmet,
            Material gear, Material ring, int layer, int agentType)
        {
            GameObject root = new("Prototype Soldier");
            root.SetActive(false);
            root.layer = layer;
            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.agentTypeID = agentType;
            agent.radius = settings.MovementSettings.radius;
            agent.height = settings.MovementSettings.height;
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.center = Vector3.up * 0.9f;
            collider.height = 1.8f;
            collider.radius = 0.45f;

            UnitNavigation navigation = root.AddComponent<UnitNavigation>();
            References(navigation, ("settings", settings));

            Transform model = new GameObject("VisualModel").transform;
            model.SetParent(root.transform, false);
            Primitive("Torso", model, PrimitiveType.Capsule, new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 0.48f, 0.40f), uniform, layer, false);
            Primitive("Helmet", model, PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0f), new Vector3(0.42f, 0.36f, 0.42f), helmet, layer, false);
            Primitive("Pack", model, PrimitiveType.Cube, new Vector3(0f, 1.15f, -0.25f), new Vector3(0.39f, 0.46f, 0.26f), gear, layer, false);
            Primitive("Left leg", model, PrimitiveType.Capsule, new Vector3(-0.15f, 0.39f, 0f), new Vector3(0.21f, 0.31f, 0.23f), gear, layer, false);
            Primitive("Right leg", model, PrimitiveType.Capsule, new Vector3(0.15f, 0.39f, 0f), new Vector3(0.21f, 0.31f, 0.23f), gear, layer, false);

            GameObject anchor = new("Selection Anchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = Vector3.up * 0.9f;
            GameObject marker = new("Selection Ring");
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = Vector3.up * 0.035f;
            LineRenderer line = marker.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.widthMultiplier = 0.085f;
            line.sharedMaterial = ring;
            line.alignment = LineAlignment.TransformZ;
            marker.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.69f, Mathf.Sin(angle) * 0.69f, 0f));
            }
            marker.SetActive(false);
            SelectionIndicator indicator = root.AddComponent<SelectionIndicator>();
            References(indicator, ("marker", marker));

            SquadUnit unit = root.AddComponent<SquadUnit>();
            References(unit, ("selectionAnchor", anchor.transform), ("selectionIndicator", indicator), ("navigation", navigation));
            root.SetActive(true);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/PrototypeSoldier.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static SelectionBox CreateHud(UnitSelection selection, UnitCommand command, RtsCameraController cameraController)
        {
            GameObject canvasObject = new("RTS HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            RectTransform panel = UiRect("Control Panel", canvasRect, new Vector2(0f, 1f), new Vector2(16f, -16f),
                new Vector2(336f, 171f), new Vector2(0f, 1f));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.055f, 0.085f, 0.095f, 0.94f);
            Text label = TextAt("Title", panel, font, "TASK FORCE  |  RTS PROTOTYPE", 18, new Vector2(12f, -9f), new Vector2(314f, 24f));
            label.fontStyle = FontStyle.Bold;
            TextAt("Controls", panel, font, "Arrows Pan   Wheel Tilt   + / - Zoom\nLeft click / Drag  Select     Shift  Toggle\nRMB Move   A Attack   S Stop   H Hold", 13,
                new Vector2(12f, -37f), new Vector2(314f, 58f));
            Text selectedText = TextAt("Selected", panel, font, "Selected  0 / 4", 15,
                new Vector2(12f, -100f), new Vector2(150f, 22f));
            selectedText.color = new Color(0.47f, 0.95f, 0.73f);
            Text statusText = TextAt("Status", panel, font, "Ready", 13,
                new Vector2(12f, -127f), new Vector2(310f, 29f));
            RectTransform buttonRect = UiRect("Reset Camera", panel, new Vector2(0f, 1f), new Vector2(188f, -96f),
                new Vector2(134f, 26f), new Vector2(0f, 1f));
            Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0.18f, 0.28f, 0.29f);
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.63f, 0.91f, 0.82f);
            button.colors = colors;
            Text buttonText = TextAt("Label", buttonRect, font, "RESET CAMERA", 12,
                new Vector2(0f, 0f), new Vector2(134f, 26f));
            buttonText.alignment = TextAnchor.MiddleCenter;

            RectTransform box = UiRect("Drag Selection", canvasRect, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.zero, new Vector2(0.5f, 0.5f));
            Image boxImage = box.gameObject.AddComponent<Image>();
            boxImage.color = new Color(0.20f, 0.95f, 0.68f, 0.12f);
            boxImage.raycastTarget = false;
            Outline outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.20f, 0.95f, 0.68f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, 1.5f);
            box.gameObject.SetActive(false);
            SelectionBox selectionBox = canvasObject.AddComponent<SelectionBox>();
            References(selectionBox, ("canvasRect", canvasRect), ("box", box));

            PrototypeHud hud = canvasObject.AddComponent<PrototypeHud>();
            References(hud, ("selection", selection), ("command", command), ("cameraController", cameraController),
                ("selectedText", selectedText), ("statusText", statusText), ("resetCameraButton", button));

            GameObject eventObject = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule module = eventObject.GetComponent<InputSystemUIInputModule>();
            const string inputPath = "Assets/InputSystem_Actions.inputactions";
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
            var actions = AssetDatabase.LoadAllAssetsAtPath(inputPath).OfType<InputActionReference>().ToArray();
            InputActionReference Ref(string name) => actions.First(a => a.action.actionMap.name == "UI" && a.action.name == name);
            module.point = Ref("Point");
            module.leftClick = Ref("Click");
            module.rightClick = Ref("RightClick");
            module.middleClick = Ref("MiddleClick");
            module.scrollWheel = Ref("ScrollWheel");
            module.move = Ref("Navigate");
            module.submit = Ref("Submit");
            module.cancel = Ref("Cancel");
            module.trackedDevicePosition = Ref("TrackedDevicePosition");
            module.trackedDeviceOrientation = Ref("TrackedDeviceOrientation");
            EditorUtility.SetDirty(module);

            return selectionBox;
        }

        private static RectTransform UiRect(string name, RectTransform parent, Vector2 anchor, Vector2 position,
            Vector2 size, Vector2 pivot)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text TextAt(string name, RectTransform parent, Font font, string content, int size,
            Vector2 position, Vector2 dimensions)
        {
            RectTransform rect = UiRect(name, parent, new Vector2(0f, 1f), position, dimensions, new Vector2(0f, 1f));
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = content;
            text.color = new Color(0.88f, 0.94f, 0.94f);
            text.raycastTarget = false;
            text.alignment = TextAnchor.UpperLeft;
            return text;
        }
    }
}
