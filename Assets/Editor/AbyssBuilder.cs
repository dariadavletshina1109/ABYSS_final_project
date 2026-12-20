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
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AbyssBuilder
{
    const string ScenePath = "Assets/Scenes/ABYSS.unity";
    static Material concrete, graphite, pale, red, redIdle, white;
    static GameObject slab;
    static Font font;

    public static void Reserve()
    {
        Generate(false);
        Build("ABYSS_MVP");
    }

    public static void Final()
    {
        Generate(true);
        Build("ABYSS_Final");
    }

    [MenuItem("ABYSS/Generate final scene")]
    public static void GenerateFinal()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Generate(true);
    }

    [MenuItem("ABYSS/Build Windows")]
    public static void BuildFinal() => Build("ABYSS_Final");

    static void Generate(bool detail)
    {
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Prefabs");
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnvironmentSetup(detail);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        MakePrefabs(out var falling);

        var route = Group("01  Traversal");
        var architecture = Group("02  Brutalist structure");
        var hazards = Group("03  Drop chamber");
        var gameplay = Group("04  Gameplay");
        var flow = Node("Game Flow", gameplay, Vector3.zero).AddComponent<GameFlow>();

        Platform(route, "Arrival", 0, 0, 0, 10, 10, 2.2f);
        Platform(route, "Approach", 0, 8, .2f, 4.4f, 3.8f);
        Platform(route, "Offset A", 2.2f, 14, .8f, 4.5f, 4.2f);
        Platform(route, "Offset B", -.8f, 20, 1.15f, 4.4f, 4.2f);
        Platform(route, "Departure dock", 0, 27, 1.15f, 7, 6);
        var lift = Platform(route, "Shuttle", 0, 33.5f, 1.15f, 4.8f, 4.6f, 1.1f);
        lift.gameObject.AddComponent<MovingPlatform>().Configure(new Vector3(0, 0, 9.4f));
        Platform(route, "Checkpoint dock", 0, 49.6f, 1.15f, 7.5f, 6.3f);
        Platform(route, "Drop chamber", 0, 57.9f, 1.15f, 5.6f, 10.6f, 1.75f);
        Platform(route, "Ascent A", -1, 66.9f, 1.5f, 4.5f, 4.4f);
        Platform(route, "Ascent B", 1.3f, 73, 2.15f, 3.8f, 4.3f);
        Platform(route, "Ascent C", -1.15f, 79, 2.75f, 4.4f, 4.4f);
        Platform(route, "Threshold", 0, 88, 3, 10, 10.2f, 2f);

        Box("Shuttle edge light", lift, new Vector3(0, .015f, 2.05f), new Vector3(4.35f, .035f, .085f), white).isStatic = false;
        Box("Dock beacon", route, new Vector3(0, 1.17f, 28.9f), new Vector3(2.5f, .035f, .075f), white);
        Box("Checkpoint line", route, new Vector3(0, 1.17f, 49f), new Vector3(5.9f, .035f, .07f), white);
        var marker = Node("Checkpoint spawn", gameplay, new Vector3(0, 1.24f, 49.5f)).transform;
        Trigger("Checkpoint", gameplay, new Vector3(0, 2.15f, 49.2f), new Vector3(7.1f, 2, 1.6f), flow, marker);
        Trigger("Finish", gameplay, new Vector3(0, 4.8f, 91.25f), new Vector3(3.5f, 3.6f, 1.05f), flow, null);

        Portal(architecture, 0, -3.1f, 0, 9, 8, 2.1f);
        Portal(architecture, 0, 26.3f, 1.15f, 6.8f, 6.4f, 1.3f);
        Portal(architecture, 0, 51, 1.15f, 7.3f, 8, 1.3f);
        Portal(architecture, 0, 90.8f, 3, 4.1f, 6.3f, 1.7f);
        Box("White exit", architecture, new Vector3(0, 6, 92.2f), new Vector3(4.1f, 6, .12f), white);
        Box("Exit lintel light", architecture, new Vector3(0, 8.44f, 90.32f), new Vector3(3.6f, .075f, .085f), white);
        Box("Illuminated sill", route, new Vector3(0, 3.025f, 90.5f), new Vector3(3.75f, .05f, .55f), white);
        Point("Exit spill", architecture, new Vector3(0, 6, 90), new Color(.77f,.83f,1f), 3.6f, 14);

        Airshaft(architecture, detail);
        DropChamber(hazards, falling);
        Player(gameplay, flow);
        Interface(flow);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Scene save failed");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "ABYSS";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
        Validate(scene);
    }

    static void EnvironmentSetup(bool detail)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.32f, .35f, .40f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.054f, .063f, .081f);
        RenderSettings.fogDensity = .018f;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.subtractiveShadowColor = new Color(.16f, .18f, .22f);

        var key = new GameObject("Directional • cold key").AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.rotation = Quaternion.Euler(43, -35, 0);
        key.color = new Color(.81f, .87f, 1f);
        key.intensity = 1.2f;
        key.shadows = LightShadows.Hard;
        RenderSettings.sun = key;

        var texture = detail ? ConcreteTexture() : null;
        concrete = Surface("Concrete", new Color(.52f,.55f,.59f), texture);
        graphite = Surface("Graphite", new Color(.27f,.30f,.35f), texture);
        pale = Surface("Pale concrete", new Color(.65f,.68f,.70f), texture);
        redIdle = Surface("Dark red", new Color(.32f,.055f,.045f), null, new Color(.28f,.017f,.011f));
        red = Surface("Warning red", new Color(.88f,.12f,.075f), null, new Color(2.9f,.06f,.028f));
        white = Surface("Signal white", new Color(.94f,.96f,1f), null, new Color(2.5f,2.65f,2.9f));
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

    static void Portal(Transform parent, float x, float z, float y, float width, float height, float depth)
    {
        var frame = Node("Concrete portal", parent, new Vector3(x,y,z)).transform;
        foreach (int side in new[] {-1, 1})
        {
            Box("Pier", frame, new Vector3(side * (width/2 + .71f), height/2 - 4f, 0),
                new Vector3(1.42f,height+8,depth), graphite, true);
        }
        Box("Lintel", frame, new Vector3(0,height,0), new Vector3(width+2.84f,1.25f,depth), concrete, true);
    }

    static void Airshaft(Transform parent, bool detail)
    {
        for (int section = 0; section < 8; section++)
        {
            float z = -10 + section * 15;
            foreach (int side in new[] {-1, 1})
            {
                float x = side * (13.8f + (section % 3) * 2.3f);
                Box("Shaft pylon", parent, new Vector3(x,-5,z), new Vector3(3.3f,39,5.4f), graphite);
                if (!detail) continue;
                Box("Stepped buttress", parent, new Vector3(x - side * 2.1f,-13,z),
                    new Vector3(1.6f,34,4.7f), concrete);
                Box("Recessed wall", parent, new Vector3(x + side * 2.9f,-7,z+5.5f),
                    new Vector3(1.9f,42,13), graphite);
                Box("Service opening", parent, new Vector3(x - side * 1.68f, 8.6f, z),
                    new Vector3(.035f,.085f,2.45f), pale);
            }
            if (detail && section % 2 == 1)
                Box("High crossbeam", parent, new Vector3(0,17,z), new Vector3(33,2.5f,4.8f), graphite);
        }

        if (!detail) return;
        Box("Arrival retaining wall", parent, new Vector3(0,4,-5.9f), new Vector3(13,15,1.7f), graphite, true);
        Box("Arrival canopy", parent, new Vector3(0,7,-1.2f), new Vector3(12,1.4f,8), concrete, true);
        Box("Arrival strip", parent, new Vector3(0,6.27f,-.7f), new Vector3(5.8f,.045f,.10f), white);
        Point("Arrival spill", parent, new Vector3(0,4,-1), new Color(.65f,.76f,1), 1.8f, 10);

        foreach (int side in new[] {-1, 1})
        {
            Box("Suspended ballast", parent, new Vector3(side*6.6f,-8.1f,35), new Vector3(3.8f,13,8), concrete);
            Box("Lower service bridge", parent, new Vector3(side*7.5f,-13,72), new Vector3(7,2,27), graphite);
            Box("Exit wing", parent, new Vector3(side*6.6f,5.3f,92.9f), new Vector3(4.5f,19,4), concrete);
            Box("Vertical exit slot", parent, new Vector3(side*4.8f,6,90.84f), new Vector3(.075f,6.4f,.07f), white);
        }
        Portal(parent, 0, 93.8f, 2.8f, 12, 12, 2.5f);
    }

    static void DropChamber(Transform parent, FallingBlock falling)
    {
        var generator = Node("Block spawner", parent, Vector3.zero).AddComponent<BlockSpawner>();
        var lanes = new Transform[3];
        var lamps = new Renderer[3];
        for (int index = 0; index < lanes.Length; index++)
        {
            float z = 54.65f + index * 3.28f;
            float x = (index - 1) * .36f;
            lanes[index] = Node("Drop point " + (index + 1), generator.transform, new Vector3(x,7.9f,z)).transform;
            Box("Overhead beam", parent, new Vector3(0,9.5f,z), new Vector3(11,1.2f,1.55f), graphite);
            lamps[index] = Box("Warning stripe " + (index + 1), parent, new Vector3(0,1.182f,z),
                new Vector3(5.3f,.05f,.12f), redIdle).GetComponent<Renderer>();
            foreach (int side in new[]{-1,1})
            {
                Box("Chamber fin", parent, new Vector3(side*4.8f,1.4f,z), new Vector3(1.35f,17,1.55f), graphite);
                Box("Red signal", parent, new Vector3(side*4.1f,3.1f,z), new Vector3(.08f,2.25f,.16f), red);
            }
        }
        Point("Red chamber spill", parent, new Vector3(0,4.4f,58), new Color(1,.13f,.08f), 4, 13);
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
        camera.farClipPlane = 175;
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
        var zone = Node(name, parent, at);
        var collider = zone.AddComponent<BoxCollider>();
        collider.size = size;
        collider.isTrigger = true;
        var body = zone.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        zone.AddComponent<RouteTrigger>().Configure(flow, marker);
    }

    static void Interface(GameFlow flow)
    {
        var canvasObject = new GameObject("05  Interface", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.matchWidthOrHeight = .5f;
        var canvas = (RectTransform)canvasObject.transform;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var start = Menu(canvas, "Start Screen", "A B Y S S", "WASD  MOVE     MOUSE  LOOK     SPACE  JUMP     ESC  PAUSE");
        ButtonAt(start, "PLAY", -36, flow.Play);
        ButtonAt(start, "QUIT", -100, flow.Quit);
        var pause = Menu(canvas, "Pause Screen", "PAUSED", "");
        ButtonAt(pause, "RESUME", -36, flow.Play);
        ButtonAt(pause, "RESTART", -100, flow.Restart);
        ButtonAt(pause, "QUIT", -164, flow.Quit);
        var finish = Menu(canvas, "Completion Screen", "ABYSS COMPLETE", "");
        var result = Label(finish, "Run statistics", "", 22, new Vector2(650,42), new Vector2(0,50), Color.white);
        ButtonAt(finish, "RESTART", -36, flow.Restart);
        ButtonAt(finish, "QUIT", -100, flow.Quit);

        var hud = Rect("HUD", canvas, Vector2.zero, Vector2.zero);
        Stretch(hud);
        var cross = Rect("Reticle", hud, new Vector2(5,5), Vector2.zero).gameObject.AddComponent<Image>();
        cross.color = new Color(.94f,.96f,1,.74f);
        cross.raycastTarget = false;
        var notice = Label(hud, "Notice", "", 17, new Vector2(620,36), new Vector2(0, -90), Color.white);
        notice.rectTransform.anchorMin = notice.rectTransform.anchorMax = new Vector2(.5f,1);
        flow.Configure(start.gameObject, pause.gameObject, finish.gameObject, hud.gameObject, notice, result);
        pause.gameObject.SetActive(false);
        finish.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);
    }

    static RectTransform Menu(RectTransform canvas, string name, string title, string instructions)
    {
        var panel = Rect(name, canvas, Vector2.zero, Vector2.zero);
        Stretch(panel);
        panel.gameObject.AddComponent<Image>().color = new Color(.016f,.019f,.026f,.91f);
        var rule = Rect("Red line", panel, new Vector2(54,3), new Vector2(0,185)).gameObject.AddComponent<Image>();
        rule.color = new Color(.76f,.12f,.10f);
        Label(panel, "Title", title, 68, new Vector2(1000,106), new Vector2(0,115), Color.white);
        if (instructions.Length > 0)
            Label(panel, "Controls", instructions, 18, new Vector2(980,44), new Vector2(0,36), new Color(.73f,.77f,.83f));
        return panel;
    }

    static void ButtonAt(RectTransform panel, string caption, float y, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(caption, panel, new Vector2(260,51), new Vector2(0,y));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.14f,.16f,.20f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1f,.55f,.53f);
        colors.pressedColor = new Color(.85f,.4f,.35f);
        button.colors = colors;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        Label(rect, "Text", caption, 20, rect.sizeDelta, Vector2.zero, Color.white);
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
        if (all.Count(item => PrefabUtility.IsAnyPrefabInstanceRoot(item.gameObject)) != 12 ||
            all.Count(item => item.TryGetComponent<RouteTrigger>(out _)) != 2 ||
            all.Count(item => item.TryGetComponent<MovingPlatform>(out _)) != 1 ||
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
        Debug.Log("ABYSS validation passed: 12 platform instances, 2 triggers, 1 shuttle, player/UI and spawner references.");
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
