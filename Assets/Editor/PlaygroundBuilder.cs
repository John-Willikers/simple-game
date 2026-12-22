using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
        const float CeilingHeight = 6f;
        const float TableHeight = 0.8f;
        const float TableSpacing = 2.8f;

        // Fruit ignores the player, so nobody gets stuck in a pile.
        const string PlayerLayer = "Ignore Raycast";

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
            var fruitPrefabs = FruitTypes.Select(BuildFruitPrefab).ToArray();
            BuildFruitPiles(fruitPrefabs);
            BuildGunStand();
            var hud = BuildHud();
            var player = BuildPlayer(hud);
            BuildTables(fruitPrefabs);
            BuildGame(player, hud);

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

            // The room is open at the top. These keep flying fruit inside, so the round can always be won.
            var upper = (WallHeight + CeilingHeight) / 2f;
            var upperHeight = CeilingHeight - WallHeight;
            Barrier("Barrier North", room, new Vector3(0f, upper, edge), new Vector3(length, upperHeight, WallThickness));
            Barrier("Barrier South", room, new Vector3(0f, upper, -edge), new Vector3(length, upperHeight, WallThickness));
            Barrier("Barrier East", room, new Vector3(edge, upper, 0f), new Vector3(WallThickness, upperHeight, RoomSize));
            Barrier("Barrier West", room, new Vector3(-edge, upper, 0f), new Vector3(WallThickness, upperHeight, RoomSize));
            Barrier("Barrier Top", room, new Vector3(0f, CeilingHeight + 0.5f, 0f), new Vector3(length, 1f, length));
        }

        /// <summary>An invisible solid box.</summary>
        static void Barrier(string name, Transform parent, Vector3 position, Vector3 size)
        {
            var barrier = new GameObject(name);
            barrier.transform.SetParent(parent, false);
            barrier.transform.localPosition = position;
            barrier.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Five piles of five: one of each fruit, with a different one on top of every pile.</summary>
        static void BuildFruitPiles(GameObject[] prefabs)
        {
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

            AddFruitCollider(type, root, model);

            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = 0.2f;
            body.angularDamping = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            AssignFruitType(root.AddComponent<FruitItem>(), "type", type);

            Directory.CreateDirectory(FruitPrefabFolder);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{FruitPrefabFolder}/{type}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Adds a solid collider that fits the model: a box for the long banana, a ball for the others.</summary>
        static void AddFruitCollider(FruitType type, GameObject target, GameObject model)
        {
            var bounds = model.GetComponentInChildren<Renderer>().bounds;
            var center = target.transform.InverseTransformPoint(bounds.center);
            Collider collider;
            if (type == FruitType.Banana)
            {
                var box = target.AddComponent<BoxCollider>();
                box.center = center;
                box.size = bounds.size;
                collider = box;
            }
            else
            {
                var ball = target.AddComponent<SphereCollider>();
                ball.center = center;
                ball.radius = bounds.extents.y;
                collider = ball;
            }
            collider.sharedMaterial = BouncyMaterial();
            collider.excludeLayers = LayerMask.GetMask(PlayerLayer);
        }

        static PhysicsMaterial BouncyMaterial()
        {
            const string path = MaterialFolder + "/Bouncy.physicMaterial";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (material == null)
            {
                material = new PhysicsMaterial();
                AssetDatabase.CreateAsset(material, path);
            }
            material.bounciness = 0.7f;
            material.bounceCombine = PhysicsMaterialCombine.Maximum;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A waist-high stand next to the spawn point with the gun on top.</summary>
        static void BuildGunStand()
        {
            var stand = new GameObject("Gun Stand").transform;
            stand.position = new Vector3(1f, 0f, -4.7f);
            Block("Post", stand, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.9f, 0.45f), Material("Wood", new Color(0.55f, 0.36f, 0.2f)));

            var gun = new GameObject("Gun");
            gun.transform.SetParent(stand, false);
            gun.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            gun.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            AddGunModel(gun.transform);
            var target = gun.AddComponent<BoxCollider>();
            target.isTrigger = true;
            target.size = new Vector3(0.4f, 0.4f, 0.5f);
            gun.AddComponent<GunItem>();
        }

        /// <summary>Adds a pistol made of blocks, pointing along the parent's forward axis.</summary>
        static void AddGunModel(Transform parent)
        {
            var metal = Material("Gun Metal", new Color(0.12f, 0.13f, 0.15f));
            var grip = Material("Gun Grip", new Color(0.3f, 0.17f, 0.09f));
            var parts = new[]
            {
                Block("Slide", parent, Vector3.zero, new Vector3(0.05f, 0.06f, 0.32f), metal),
                Block("Barrel", parent, new Vector3(0f, 0.005f, 0.17f), new Vector3(0.028f, 0.028f, 0.04f), metal),
                Block("Sight", parent, new Vector3(0f, 0.036f, 0.13f), new Vector3(0.01f, 0.015f, 0.02f), metal),
                Block("Trigger", parent, new Vector3(0f, -0.05f, -0.02f), new Vector3(0.012f, 0.045f, 0.015f), metal),
                Block("Grip", parent, new Vector3(0f, -0.09f, -0.115f), new Vector3(0.045f, 0.16f, 0.07f), grip)
            };
            parts[4].transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            foreach (var part in parts)
                Object.DestroyImmediate(part.GetComponent<Collider>());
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

        static FirstPersonController BuildPlayer(GameHud hud)
        {
            // Spawns by the south wall, looking north over the whole room.
            // On the Ignore Raycast layer, so the player's own body does not block what they aim at.
            var player = new GameObject("Player") { tag = "Player", layer = LayerMask.NameToLayer(PlayerLayer) };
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
            held.transform.localPosition = new Vector3(-0.38f, -0.33f, 0.8f);
            AssignAll(held, "models", FruitTypes.Select(type => AddFruitModel(type, held.transform)).ToArray());

            var controller = player.AddComponent<FirstPersonController>();
            Assign(controller, "view", eyes.transform);
            BuildHeldGun(player, eyes.transform);
            var interactor = player.AddComponent<PlayerInteractor>();
            Assign(interactor, "view", eyes.transform);
            Assign(interactor, "heldFruit", held);
            Assign(interactor, "hud", hud);
            return controller;
        }

        static void BuildHeldGun(GameObject player, Transform eyes)
        {
            var held = new GameObject("Held Gun");
            held.transform.SetParent(eyes, false);
            held.transform.localPosition = new Vector3(0.26f, -0.2f, 0.55f);
            AddGunModel(held.transform);

            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(flash.GetComponent<Collider>());
            flash.name = "Muzzle Flash";
            flash.transform.SetParent(held.transform, false);
            flash.transform.localPosition = new Vector3(0f, 0.005f, 0.24f);
            flash.transform.localScale = new Vector3(0.09f, 0.09f, 0.14f);
            var glow = Material("Muzzle Flash", new Color(1f, 0.8f, 0.3f));
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            glow.SetColor("_EmissionColor", new Color(3f, 1.8f, 0.5f));
            flash.GetComponent<Renderer>().sharedMaterial = glow;
            var light = flash.AddComponent<Light>();
            light.color = new Color(1f, 0.8f, 0.4f);
            light.range = 5f;
            light.intensity = 4f;
            flash.SetActive(false);
            held.SetActive(false);

            var speaker = eyes.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;

            var gun = player.AddComponent<PlayerGun>();
            Assign(gun, "view", eyes);
            Assign(gun, "model", held);
            Assign(gun, "muzzleFlash", flash);
            Assign(gun, "speaker", speaker);
        }

        static void BuildTables(GameObject[] fruitPrefabs)
        {
            var tables = new GameObject("Tables").transform;
            var wood = Material("Wood", new Color(0.55f, 0.36f, 0.2f));
            for (var i = 0; i < FruitTypes.Length; i++)
                BuildTable(FruitTypes[i], fruitPrefabs[i], tables, new Vector3((i - 2) * TableSpacing, 0f, 5.5f), wood);
        }

        static void BuildTable(FruitType type, GameObject loosePrefab, Transform parent, Vector3 position, Material wood)
        {
            var root = new GameObject(type + " Table");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            Block("Top", root.transform, new Vector3(0f, TableHeight - 0.05f, 0f), new Vector3(1.6f, 0.1f, 0.9f), wood);
            foreach (var x in new[] { -0.7f, 0.7f })
                foreach (var z in new[] { -0.35f, 0.35f })
                    Block("Leg", root.transform, new Vector3(x, (TableHeight - 0.1f) / 2f, z), new Vector3(0.1f, TableHeight - 0.1f, 0.1f), wood);
            BuildSign(type, root.transform, wood);

            // Covers the space above the table too, so aiming at the stacked fruit works.
            var target = root.AddComponent<BoxCollider>();
            target.isTrigger = true;
            target.center = new Vector3(0f, 0.7f, 0f);
            target.size = new Vector3(1.6f, 1.4f, 0.9f);

            // Bananas lie flat, so the top one has to sit lower to touch the others.
            var topHeight = type == FruitType.Banana ? 0.08f : 0.22f;
            var stack = Enumerable.Range(0, 5).Select(i =>
            {
                var slot = new GameObject($"Stack {i + 1}");
                slot.transform.SetParent(root.transform, false);
                slot.transform.localPosition = Vector3.up * TableHeight + StackOffset(i, type == FruitType.Banana ? 0.12f : 0.2f, topHeight);
                AddFruitCollider(type, slot, AddFruitModel(type, slot.transform));
                slot.SetActive(false);
                return slot;
            }).ToArray();

            var table = root.AddComponent<FruitTable>();
            AssignAll(table, "stack", stack);
            Assign(table, "loosePrefab", loosePrefab.GetComponent<FruitItem>());
            AssignFruitType(table, "accepts", type);
        }

        /// <summary>A board behind the table with the fruit's name, and its model on top.</summary>
        static void BuildSign(FruitType type, Transform table, Material wood)
        {
            var board = Material("Sign", new Color(0.95f, 0.9f, 0.78f));
            Block("Sign Post", table, new Vector3(0f, 0.9f, 0.55f), new Vector3(0.1f, 1.8f, 0.1f), wood);
            Block("Sign Board", table, new Vector3(0f, 1.8f, 0.5f), new Vector3(1.4f, 0.4f, 0.06f), board);

            var model = new GameObject("Sign Fruit").transform;
            model.SetParent(table, false);
            model.localPosition = new Vector3(0f, 2f, 0.5f);
            AddFruitModel(type, model);

            var canvas = new GameObject("Sign Text").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var area = (RectTransform)canvas.transform;
            area.SetParent(table, false);
            area.localPosition = new Vector3(0f, 1.8f, 0.465f);
            area.sizeDelta = new Vector2(280f, 80f);
            area.localScale = Vector3.one * 0.005f;
            var label = Label("Text", area, new Vector2(0.5f, 0.5f), Vector2.zero, area.sizeDelta, 48);
            label.text = type.ToString();
            label.color = new Color(0.2f, 0.13f, 0.08f);
            Object.DestroyImmediate(label.GetComponent<Outline>());
        }

        static void BuildGame(FirstPersonController player, GameHud hud)
        {
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var center = new Vector2(0.5f, 0.5f);
            var winScreen = Panel("Win Screen", hud.transform, center, Vector2.zero, Vector2.zero);
            winScreen.rectTransform.anchorMin = Vector2.zero;
            winScreen.rectTransform.anchorMax = Vector2.one;
            winScreen.color = new Color(0.05f, 0.1f, 0.05f, 0.85f);
            Label("Title", winScreen.transform, center, new Vector2(0f, 60f), new Vector2(1000f, 80f), 48).text =
                "You won, you're a good gamer!";

            var face = Panel("Awesome Button", winScreen.transform, center, new Vector2(0f, -50f), new Vector2(240f, 70f));
            face.color = new Color(0.95f, 0.6f, 0.1f);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            Label("Text", face.transform, center, Vector2.zero, face.rectTransform.sizeDelta, 30).text = "Awesome!";
            winScreen.gameObject.SetActive(false);

            var game = new GameObject("Game").AddComponent<TidyUpGame>();
            Assign(game, "player", player);
            Assign(game, "hud", hud);
            Assign(game, "winScreen", winScreen.gameObject);
            Assign(game, "playAgain", button);
        }

        static GameHud BuildHud()
        {
            var canvas = new GameObject("HUD").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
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
            Assign(hud, "progress", Label("Progress", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(200f, 50f), 34));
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

        static void AssignFruitType(Object target, string field, FruitType type)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).enumValueIndex = (int)type;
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
