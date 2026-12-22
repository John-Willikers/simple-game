using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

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

        const float RoomSize = 16f;
        const float WallHeight = 3f;
        const float WallThickness = 0.5f;

        [MenuItem("Tools/Build Playground")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            BuildRoom();
            BuildPlayer();
            BuildHud();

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

        static void BuildPlayer()
        {
            // Spawns by the south wall, looking north over the whole room.
            var player = new GameObject("Player") { tag = "Player" };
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

            Assign(player.AddComponent<FirstPersonController>(), "view", eyes.transform);
        }

        static void BuildHud()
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
    }
}
