using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SimpleGame.EditorTools
{
    /// <summary>
    /// Generates Playground.unity, so the scene never has to be edited by hand. Run it from the menu, or with
    /// <c>-executeMethod SimpleGame.EditorTools.PlaygroundBuilder.Build</c>.
    /// </summary>
    public static class PlaygroundBuilder
    {
        const string ScenePath = "Assets/Scenes/Playground.unity";
        const string MaterialFolder = "Assets/Materials";
        const string FruitModelFolder = "Assets/Art/Fruit";
        const string FruitPrefabFolder = "Assets/Prefabs/Fruit";

        const float RoomSize = 16f;
        const float WallHeight = 3f;
        const float WallThickness = 0.5f;

        static readonly FruitType[] FruitTypes = (FruitType[])Enum.GetValues(typeof(FruitType));

        static readonly Vector3[] PileCenters =
        {
            new Vector3(-5f, 0f, -3f), new Vector3(-2.5f, 0f, -1.8f), new Vector3(0f, 0f, -3f),
            new Vector3(2.5f, 0f, -1.8f), new Vector3(5f, 0f, -3f)
        };

        [MenuItem("Tools/Build Playground")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            BuildRoom();
            BuildFruitPiles();
            var hud = BuildHud();
            BuildPlayer(hud);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static void BuildLighting()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.4f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
        }

        static void BuildRoom()
        {
            var room = new GameObject("Room").transform;
            var floor = Material("Floor", new Color(0.45f, 0.62f, 0.4f));
            var wall = Material("Wall", new Color(0.85f, 0.8f, 0.7f));
            var edge = (RoomSize + WallThickness) / 2f;
            var length = RoomSize + WallThickness * 2f;

            Block("Floor", room, new Vector3(0f, -0.25f, 0f), new Vector3(length, 0.5f, length), floor);
            Block("Wall North", room, new Vector3(0f, WallHeight / 2f, edge), new Vector3(length, WallHeight, WallThickness), wall);
            Block("Wall South", room, new Vector3(0f, WallHeight / 2f, -edge), new Vector3(length, WallHeight, WallThickness), wall);
            Block("Wall East", room, new Vector3(edge, WallHeight / 2f, 0f), new Vector3(WallThickness, WallHeight, RoomSize), wall);
            Block("Wall West", room, new Vector3(-edge, WallHeight / 2f, 0f), new Vector3(WallThickness, WallHeight, RoomSize), wall);
        }

        /// <summary>Five piles of five: one of each fruit, with a different one on top of every pile.</summary>
        static void BuildFruitPiles()
        {
            var prefabs = FruitTypes.Select(BuildFruitPrefab).ToArray();
            var piles = new GameObject("Fruit Piles").transform;
            for (var pile = 0; pile < PileCenters.Length; pile++)
            {
                for (var i = 0; i < prefabs.Length; i++)
                {
                    var fruit = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[(pile + i) % prefabs.Length], piles);
                    fruit.transform.SetPositionAndRotation(PileCenters[pile] + StackOffset(i, 0.24f, 0.2f),
                        Quaternion.Euler(0f, pile * 40f + i * 75f, 0f));
                }
            }
        }

        /// <summary>Four fruits in a square and a fifth resting on top of them.</summary>
        static Vector3 StackOffset(int index, float spread, float topHeight)
        {
            return index == 4
                ? new Vector3(0f, topHeight, 0f)
                : new Vector3(index % 2 == 0 ? -spread : spread, 0f, index < 2 ? -spread : spread);
        }

        static GameObject BuildFruitPrefab(FruitType type)
        {
            var root = new GameObject(type.ToString());
            var model = AddFruitModel(type, root.transform);

            var collider = root.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.center = model.GetComponentInChildren<Renderer>().bounds.center;
            collider.radius = 0.2f;

            var item = new SerializedObject(root.AddComponent<FruitItem>());
            item.FindProperty("type").enumValueIndex = (int)type;
            item.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(FruitPrefabFolder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{FruitPrefabFolder}/{type}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Adds a fruit's model, scaled to its size in the game and standing on the parent's origin.</summary>
        static GameObject AddFruitModel(FruitType type, Transform parent)
        {
            var path = $"{FruitModelFolder}/{type.ToString().ToLowerInvariant()}.fbx";
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            model.name = "Model";

            var bounds = model.GetComponentInChildren<Renderer>().bounds;
            var scale = FruitSize(type) / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            model.transform.localScale *= scale;
            model.transform.position = -scale * new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            model.transform.SetParent(parent, false);
            return model;
        }

        /// <summary>Length of the fruit's longest side in meters. Larger than life, so they are easy to see.</summary>
        static float FruitSize(FruitType type) => type switch
        {
            FruitType.Banana => 0.42f,
            FruitType.Grapes => 0.38f,
            FruitType.Strawberry => 0.28f,
            _ => 0.32f
        };

        static void BuildPlayer(GameHud hud)
        {
            // Spawns by the south wall, looking north over the whole room.
            // On the Ignore Raycast layer, so the player's own body does not block what they aim at.
            var player = new GameObject("Player") { tag = "Player", layer = LayerMask.NameToLayer("Ignore Raycast") };
            player.transform.position = new Vector3(0f, 0.05f, -6.5f);

            var body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);

            var eyes = new GameObject("Main Camera") { tag = "MainCamera" };
            eyes.transform.SetParent(player.transform, false);
            eyes.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var camera = eyes.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 70f;
            eyes.AddComponent<AudioListener>();

            var held = new GameObject("Held Fruit").AddComponent<HeldFruitView>();
            held.transform.SetParent(eyes.transform, false);
            held.transform.localPosition = new Vector3(0.35f, -0.42f, 0.8f);
            AssignAll(held, "models", FruitTypes.Select(type => AddFruitModel(type, held.transform)).ToArray());

            Assign(player.AddComponent<FirstPersonController>(), "view", eyes.transform);
            var interactor = player.AddComponent<PlayerInteractor>();
            Assign(interactor, "view", eyes.transform);
            Assign(interactor, "heldFruit", held);
            Assign(interactor, "hud", hud);
        }

        static GameHud BuildHud()
        {
            var canvas = new GameObject("HUD").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var crosshair = new GameObject("Crosshair").AddComponent<Image>();
            crosshair.transform.SetParent(canvas.transform, false);
            crosshair.rectTransform.sizeDelta = new Vector2(6f, 6f);
            crosshair.raycastTarget = false;
            crosshair.gameObject.AddComponent<Outline>().effectColor = Color.black;

            var center = new Vector2(0.5f, 0.5f);
            var bottom = new Vector2(0.5f, 0f);
            var hud = canvas.gameObject.AddComponent<GameHud>();
            Assign(hud, "prompt", Label("Prompt", canvas.transform, center, new Vector2(0f, -45f), new Vector2(600f, 36f), 22));
            Assign(hud, "message", Label("Message", canvas.transform, center, new Vector2(0f, 110f), new Vector2(900f, 60f), 36));
            Assign(hud, "carried", Label("Carried", canvas.transform, bottom, new Vector2(0f, 92f), new Vector2(200f, 36f), 26));
            AssignAll(hud, "slots", FruitTypes.Select((type, i) =>
            {
                var slot = Panel(type + " Slot", canvas.transform, bottom, new Vector2((i - 2) * 170f, 42f), new Vector2(160f, 48f));
                Label("Text", slot.transform, center, Vector2.zero, slot.rectTransform.sizeDelta, 20);
                return slot;
            }).ToArray());
            return hud;
        }

        static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var panel = new GameObject(name).AddComponent<Image>();
            Arrange(panel, parent, anchor, position, size);
            panel.color = new Color(0f, 0f, 0f, 0.55f);
            panel.raycastTarget = false;
            return panel;
        }

        static Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var label = new GameObject(name).AddComponent<Text>();
            Arrange(label, parent, anchor, position, size);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return label;
        }

        static void Arrange(Graphic graphic, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = graphic.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block;
        }

        static Material Material(string name, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                if (!AssetDatabase.IsValidFolder(MaterialFolder))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Sets a private serialized reference on a component.</summary>
        static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets a private serialized array of references on a component.</summary>
        static void AssignAll(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
