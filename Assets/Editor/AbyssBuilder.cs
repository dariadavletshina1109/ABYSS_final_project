using System;
using System.IO;
using System.Linq;
using Abyss;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class AbyssBuilder
{
    const string ScenePath = "Assets/Scenes/ABYSS.unity";
    static Material concrete, graphite, pale, red, redIdle, white;
    static GameObject slab;
    static Font font;

    public static void Final()
    {
        Generate();
        Build("ABYSS_V2");
    }

    [MenuItem("ABYSS/Generate final scene")]
    public static void GenerateFinal()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Generate();
    }

    [MenuItem("ABYSS/Build Windows")]
    public static void BuildFinal() => Build("ABYSS_V2");

    static void Generate()
    {
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Prefabs");
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnvironmentSetup();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        MakePrefabs(out var falling);

        var gameplay = Group("04  Player and game flow");
        var flow = Node("Game Flow", gameplay, Vector3.zero).AddComponent<GameFlow>();
        var fading = AssembleLevel(gameplay, flow, falling);
        Player(gameplay, flow);
        Interface(flow, fading);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Scene save failed");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "ABYSS";
        PlayerSettings.bundleVersion = "2.0";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
        Validate(scene);
    }

    static void EnvironmentSetup()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.37f, .38f, .41f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.045f, .050f, .062f);
        RenderSettings.fogDensity = .0105f;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.subtractiveShadowColor = new Color(.16f, .18f, .22f);

        var key = new GameObject("Directional • cold key").AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.rotation = Quaternion.Euler(43, -35, 0);
        key.color = new Color(.94f, .95f, 1f);
        key.intensity = .87f;
        key.shadows = LightShadows.Soft;
        RenderSettings.sun = key;

        var texture = ConcreteTexture();
        concrete = Surface("Concrete", new Color(.37f,.39f,.41f), texture);
        graphite = Surface("Graphite", new Color(.24f,.25f,.28f), texture);
        pale = Surface("Pale concrete", new Color(.52f,.54f,.55f), texture);
        redIdle = Surface("Dark red", new Color(.32f,.055f,.045f), null, new Color(.28f,.017f,.011f));
        white = Luminous("Signal white", new Color(1.55f,1.55f,1.52f));
        red = Luminous("Warning red", new Color(1.65f,.052f,.025f));
        slate = Surface("Slate", new Color(.29f,.34f,.40f));
        basalt = Surface("Basalt", new Color(.13f,.14f,.17f));
        ash = Surface("Ash", new Color(.5f,.52f,.54f), texture);
        guide = Surface("Path guide", new Color(.63f,.65f,.66f), null, new Color(.36f,.38f,.41f));
        Bloom();
    }

    static Material Luminous(string name, Color color)
    {
        var material = Surface(name, color);
        material.shader = Shader.Find("Universal Render Pipeline/Unlit");
        material.SetColor("_BaseColor", color);
        material.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D ConcreteTexture()
    {
        const string path = "Assets/Materials/Concrete Grain.asset";
        var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (saved) return saved;
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, true) { name = "Concrete Grain", anisoLevel = 2 };
        var colors = new Color[size * size];
        var random = new System.Random(13420);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float mottling = Mathf.PerlinNoise(x * .038f + 2, y * .044f + 2);
            float fine = (float)random.NextDouble();
            float seam = y % 64 == 0 ? .16f : 0f;
            float shade = .79f + mottling * .17f + fine * .079f - seam;
            int dx = x % 64 - 7, dy = y % 64 - 8;
            if (dx * dx + dy * dy < 5) shade *= .64f;
            colors[y * size + x] = new Color(shade, shade, shade);
        }
        texture.SetPixels(colors);
        texture.Apply(true, true);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    static Material Surface(string name, Color color, Texture texture = null, Color emission = default)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .13f);
        if (emission.maxColorComponent > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static void MakePrefabs(out FallingBlock block)
    {
        var template = new GameObject("Concrete Platform");
        var body = Box("Solid concrete", template.transform, Vector3.down * .5f, Vector3.one, concrete, true);
        body.isStatic = false;
        var edge = Box("Pale edge", template.transform, new Vector3(0,-.12f,.499f),
            new Vector3(.96f,.065f,.006f), pale);
        edge.isStatic = false;
        var near = Box("Approach edge", template.transform, new Vector3(0,-.12f,-.499f),
            new Vector3(.96f,.065f,.006f), pale);
        near.isStatic = false;
        slab = PrefabUtility.SaveAsPrefabAsset(template, "Assets/Prefabs/Concrete Platform.prefab");
        UnityEngine.Object.DestroyImmediate(template);

        var hazard = Box("Falling Block", null, Vector3.zero, Vector3.one, graphite, true);
        hazard.isStatic = false;
        var rigidbody = hazard.AddComponent<Rigidbody>();
        rigidbody.mass = 38;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        hazard.AddComponent<FallingBlock>();
        var stripe = Box("Warning stripe", hazard.transform, new Vector3(0,-.27f,-.501f),
            new Vector3(.88f,.085f,.012f), red);
        stripe.isStatic = false;
        hazard.transform.localScale = new Vector3(1.75f, 2.1f, 1.6f);
        block = PrefabUtility.SaveAsPrefabAsset(hazard, "Assets/Prefabs/Falling Block.prefab").GetComponent<FallingBlock>();
        UnityEngine.Object.DestroyImmediate(hazard);
    }

    static Transform Platform(Transform parent, string name, float x, float z, float top, float w, float d, float h = 1.3f)
    {
        var root = Node(name, parent, new Vector3(x,top,z)).transform;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(slab, root);
        instance.transform.localScale = new Vector3(w,h,d);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        return root;
    }

    static void DropChamber(Transform parent, FallingBlock falling)
    {
        var generator = Node("Block spawner", parent, Vector3.zero).AddComponent<BlockSpawner>();
        var lanes = new Transform[3];
        var lamps = new Renderer[3];
        for (int index = 0; index < lanes.Length; index++)
        {
            float z = 52.9f + index * 5.15f;
            float x = (index - 1) * .36f;
            lanes[index] = Node("Drop point " + (index + 1), generator.transform, new Vector3(x,7.9f,z)).transform;
            Box("Overhead beam", parent, new Vector3(0,9.5f,z), new Vector3(8.5f,1.2f,.96f), graphite);
            lamps[index] = Box("Warning stripe " + (index + 1), parent, new Vector3(0,1.182f,z),
                new Vector3(6.7f,.05f,.12f), redIdle).GetComponent<Renderer>();
            foreach (int side in new[]{-1,1})
            {
                Box("Chamber fin", parent, new Vector3(side*4.8f,1.4f,z), new Vector3(1.35f,17,1.55f), graphite);
                Box("Red signal", parent, new Vector3(side*4.1f,3.1f,z), new Vector3(.08f,2.25f,.16f), red);
            }
        }
        Point("Red chamber spill", parent, new Vector3(0,4.4f,58), new Color(1,.13f,.08f), 1.65f, 15);
        generator.Configure(falling, lanes, lamps, redIdle, red);
    }

    static void Player(Transform parent, GameFlow flow)
    {
        var player = Node("First Person", parent, new Vector3(0,.075f,0));
        var controller = player.AddComponent<CharacterController>();
        controller.center = Vector3.up * .9f;
        controller.height = 1.8f;
        controller.radius = .32f;
        controller.skinWidth = .035f;
        controller.stepOffset = .22f;
        controller.minMoveDistance = 0;
        var camera = Node("Eyes", player.transform, Vector3.up * 1.61f).AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.fieldOfView = 65;
        camera.farClipPlane = 220;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.nearClipPlane = .06f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.allowMSAA = false;

        var hurtbox = Node("Hazard contact", player.transform, Vector3.up * .87f).AddComponent<CapsuleCollider>();
        hurtbox.isTrigger = true;
        hurtbox.height = 1.68f;
        hurtbox.radius = .30f;
        player.AddComponent<FirstPerson>().Configure(camera.transform, flow);
    }

    static void Trigger(string name, Transform parent, Vector3 at, Vector3 size, GameFlow flow, Transform marker)
    {
        TriggerBody(name, parent, at, size).AddComponent<RouteTrigger>().Configure(flow, marker);
    }

    static GameObject TriggerBody(string name, Transform parent, Vector3 at, Vector3 size)
    {
        var zone = Node(name, parent, at);
        var collider = zone.AddComponent<BoxCollider>();
        collider.size = size;
        collider.isTrigger = true;
        var body = zone.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        return zone;
    }

    static Text Label(RectTransform parent, string name, string value, int size, Vector2 bounds, Vector2 at, Color color)
    {
        var text = Rect(name, parent, bounds, at).gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.color = color;
        return text;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
    }

    static Transform Group(string name) => Node(name, null, Vector3.zero).transform;

    static GameObject Node(string name, Transform parent, Vector3 local)
    {
        var node = new GameObject(name);
        node.transform.SetParent(parent, false);
        node.transform.localPosition = local;
        return node;
    }

    static GameObject Box(string name, Transform parent, Vector3 local, Vector3 size, Material material, bool solid = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = local;
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        box.isStatic = true;
        return box;
    }

    static void Point(string name, Transform parent, Vector3 at, Color color, float intensity, float range)
    {
        var light = Node(name, parent, at).AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    static void Validate(Scene scene)
    {
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        if (all.Any(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) != 0))
            throw new InvalidOperationException("A scene object has a missing script");
        if (all.Count(item => PrefabUtility.IsAnyPrefabInstanceRoot(item.gameObject)) != 25 ||
            all.Count(item => item.TryGetComponent<RouteTrigger>(out _)) != 3 ||
            all.Count(item => item.TryGetComponent<ZoneTrigger>(out _)) != 2 ||
            all.Count(item => item.TryGetComponent<FadingPlatform>(out _)) != 2 ||
            all.Count(item => item.TryGetComponent<MovingPlatform>(out _)) != 2 ||
            all.Count(item => item.TryGetComponent<BlockSpawner>(out _)) != 1 ||
            all.Count(item => item.TryGetComponent<FirstPerson>(out _)) != 1 ||
            all.Count(item => item.TryGetComponent<GameFlow>(out _)) != 1)
            throw new InvalidOperationException("Unexpected traversal or gameplay object count");
        foreach (var behaviour in all.SelectMany(item => item.GetComponents<MonoBehaviour>())
                     .Where(component => component.GetType().Namespace == "Abyss"))
        {
            var properties = new SerializedObject(behaviour).GetIterator();
            while (properties.NextVisible(true))
            {
                if (properties.propertyType != SerializedPropertyType.ObjectReference || properties.name == "m_Script")
                    continue;
                bool optional = behaviour is RouteTrigger && properties.name == "checkpoint" && behaviour.name == "Finish";
                if (!optional && !properties.objectReferenceValue)
                    throw new InvalidOperationException(behaviour.name + " lacks " + properties.propertyPath);
            }
        }
        Debug.Log("ABYSS validation passed: 25 platform instances, 3 route triggers, 2 zone triggers, 2 moving and 2 fading platforms, player/UI and spawner references.");
    }

    static void Build(string directory)
    {
        if (!File.Exists(ScenePath)) throw new FileNotFoundException(ScenePath);
        string output = "Builds/" + directory + "/ABYSS.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, output,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new InvalidOperationException("Windows build: " + report.summary.result);
        Debug.Log("ABYSS Windows build succeeded: " + output);
    }
}
