using System;
using System.Collections.Generic;
using Abyss;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class AbyssBuilder
{
    static Material slate, basalt, ash, guide;
    static readonly List<Bounds> routeBounds = new();
    static readonly List<Vector3> departures = new();

    static FadingPlatform[] AssembleLevel(Transform gameplay, GameFlow flow, FallingBlock falling)
    {
        routeBounds.Clear();
        departures.Clear();
        var descent = Group("01  DESCENT");
        var collapse = Group("02  COLLAPSE");
        var ascension = Group("03  ASCENSION");
        var first = Node("Platforms", descent, Vector3.zero).transform;
        var second = Node("Platforms", collapse, Vector3.zero).transform;
        var third = Node("Platforms", ascension, Vector3.zero).transform;
        var platforms = new List<FadingPlatform>();

        Plate(first, "Arrival", 0, 0, 0, 10, 24, 2);
        Plate(first, "Rift lip", 0, 15.2f, -.25f, 5, 4.2f);
        Plate(first, "Cold step", 2, 22, -.7f, 5, 6);
        Plate(first, "Suspended slab", 5, 30, -1.25f, 6, 6);
        Plate(first, "Overlook", 8, 38, -1.8f, 8, 6);
        Plate(first, "Split terrace", 8, 49, -2, 9, 12, 2.2f);
        Plate(first, "Long ledge", 5, 61, -1.55f, 9, 9);
        Plate(first, "Under the blade", 0, 74, -1.55f, 9, 13);
        Plate(first, "Transfer court", -4, 91, -1.4f, 14, 17, 2.4f);

        Plate(second, "East landing", 8, 93, -.95f, 6, 6);
        var shuttle = Plate(second, "East shuttle", 15.3f, 93, -.95f, 5, 5, 1.15f);
        Shuttle(shuttle, new Vector3(11.4f, 0, 0));
        Plate(second, "Far dock", 34, 93, -.95f, 6, 8);
        platforms.Add(Fade(Plate(second, "Fracture A", 42, 93, -.75f, 6, 6)));
        platforms.Add(Fade(Plate(second, "Fracture B", 49, 93, -.55f, 4, 5)));
        Plate(second, "Corner landing", 56, 96, -.25f, 6, 6);
        Plate(second, "Fall gallery", 56, 111, 0, 7.2f, 20, 2.1f);
        Plate(second, "Last gallery step", 56, 126, .3f, 6.5f, 6);
        Plate(second, "Upper refuge", 54, 138, .55f, 10, 14, 2.6f);

        Plate(third, "White approach", 54, 151, 1.05f, 8, 8);
        var lift = Plate(third, "Ascending shuttle", 54, 158.7f, 1.05f, 6, 4.4f);
        Shuttle(lift, new Vector3(0, 2.6f, 3.5f));
        Plate(third, "Lift reception", 54, 170, 3.65f, 7, 8);
        Plate(third, "Hanging stair", 51, 180, 4.25f, 6, 8);
        Plate(third, "Cantilever", 48, 191, 4.85f, 8, 10);
        Plate(third, "Upper apron", 48, 205, 5.45f, 11, 14, 2f);
        Plate(third, "Light court", 48, 224, 6.05f, 16, 20, 2.8f);

        Checkpoint(first, flow, "01", new Vector3(-4,-1.4f,90), 90);
        Checkpoint(second, flow, "02", new Vector3(54,.55f,139), 0);
        Zone(second, flow, "02  /  COLLAPSE", new Vector3(8,.05f,93), new Vector3(5.8f,2.8f,6));
        Zone(third, flow, "03  /  ASCENSION", new Vector3(54,1.95f,150), new Vector3(7.8f,2.5f,7));
        Trigger("Finish", third, new Vector3(48,8.2f,230.6f), new Vector3(10,4.3f,2), flow, null);

        MakeDescent(Node("Architecture", descent, Vector3.zero).transform);
        MakeCollapse(Node("Architecture", collapse, Vector3.zero).transform);
        MakeAscension(Node("Architecture", ascension, Vector3.zero).transform);
        DropChamber(Node("Fall gallery hazards", collapse, new Vector3(56,-1.15f,53.1f)).transform, falling);
        CheckRoute();
        return platforms.ToArray();
    }

    static Transform Plate(Transform parent, string name, float x, float z, float top, float width, float depth, float thickness = 1.1f)
    {
        var root = Platform(parent, name, x, z, top, width, depth, thickness);
        routeBounds.Add(new Bounds(root.position, new Vector3(width,0,depth)));
        departures.Add(Vector3.zero);
        Box("Landing guide", root, new Vector3(0,.018f,-depth/2+.25f),
            new Vector3(Mathf.Min(width * .46f,3.6f),.032f,.085f), guide).isStatic = false;
        Box("Departure guide", root, new Vector3(0,.018f,depth/2-.25f),
            new Vector3(Mathf.Min(width * .46f,3.6f),.032f,.085f), guide).isStatic = false;
        return root;
    }

    static void Shuttle(Transform root, Vector3 travel)
    {
        departures[departures.Count - 1] = travel;
        root.gameObject.AddComponent<MovingPlatform>().Configure(travel);
    }

    static FadingPlatform Fade(Transform root)
    {
        var surface = root.GetComponentInChildren<BoxCollider>();
        var renderers = root.GetComponentsInChildren<Renderer>();
        foreach (var renderer in renderers) renderer.gameObject.isStatic = false;
        var platform = root.gameObject.AddComponent<FadingPlatform>();
        platform.Configure(surface, renderers, red);
        return platform;
    }

    static void Checkpoint(Transform parent, GameFlow flow, string number, Vector3 at, float yaw)
    {
        var marker = Node("Respawn " + number, parent, at + Vector3.up * .08f).transform;
        marker.rotation = Quaternion.Euler(0,yaw,0);
        Trigger("Checkpoint " + number, parent, at + Vector3.up, new Vector3(8.5f,2.3f,5.5f), flow, marker);
        Box("Checkpoint bar", parent, at + new Vector3(0,.018f,-2), new Vector3(7,.035f,.10f), white);
        Box("Checkpoint bar", parent, at + new Vector3(0,.018f,-1.65f), new Vector3(7,.035f,.045f), guide);
    }

    static void Zone(Transform parent, GameFlow flow, string title, Vector3 at, Vector3 size)
    {
        var zone = TriggerBody(title, parent, at, size).AddComponent<ZoneTrigger>();
        zone.Configure(flow, title);
    }

    static void CheckRoute()
    {
        for (int i = 1; i < routeBounds.Count; i++)
        {
            Bounds from = routeBounds[i-1], to = routeBounds[i];
            from.center += departures[i-1];
            float dx = Mathf.Max(0, Mathf.Abs(from.center.x - to.center.x) - from.extents.x - to.extents.x);
            float dz = Mathf.Max(0, Mathf.Abs(from.center.z - to.center.z) - from.extents.z - to.extents.z);
            float rise = to.center.y - from.center.y;
            float jumpSpeed = Mathf.Sqrt(2f * FirstPerson.Gravity * FirstPerson.JumpHeight);
            float discriminant = jumpSpeed * jumpSpeed - 2f * FirstPerson.Gravity * rise;
            float flight = (jumpSpeed + Mathf.Sqrt(Mathf.Max(0,discriminant))) / FirstPerson.Gravity;
            if (discriminant < 0f || new Vector2(dx,dz).magnitude + .95f > flight * FirstPerson.Speed)
                throw new InvalidOperationException($"Jump {i}->{i+1} does not have a landing margin.");
        }
        Debug.Log($"ABYSS geometry check: {routeBounds.Count - 1} jumps with landing margin.");
    }

    static void MakeDescent(Transform root)
    {
        Box("Vestibule rear", root, new Vector3(0,2,-10.5f), new Vector3(11,10,2), basalt, true);
        Box("Vestibule ceiling", root, new Vector3(-.45f,5.35f,1), new Vector3(11,3.4f,22), graphite, true);
        Box("West wall", root, new Vector3(-5.7f,1.9f,1.4f), new Vector3(2.2f,9,22), basalt, true);
        Box("East wall", root, new Vector3(6.2f,2.5f,-2.8f), new Vector3(2.5f,10,15), slate, true);
        Box("Ceiling incision", root, new Vector3(-2.25f,3.62f,1), new Vector3(.075f,.04f,13), guide);
        for (int i = 0; i < 3; i++)
            Box("Vestibule threshold", root, new Vector3(0,.015f,10+i*.45f), new Vector3(8,.03f,.045f), guide);

        Monolith(root, "Tilted shoulder", new Vector3(-16,-7,20), new Vector3(11,49,12), new Vector3(-6,24,12), slate);
        Monolith(root, "Counterweight", new Vector3(21,-12,37), new Vector3(15,38,12), new Vector3(8,-21,-8), graphite);
        Monolith(root, "High split mass", new Vector3(26,16,54), new Vector3(16,7,32), new Vector3(0,-27,-8), basalt);
        Monolith(root, "Fallen blade", new Vector3(-12,-4,56), new Vector3(5,44,18), new Vector3(8,-24,-27), slate);
        Monolith(root, "Far monolith", new Vector3(-27,-7,71), new Vector3(12,52,17), new Vector3(-12,14,6), basalt);
        Monolith(root, "Floating overhang", new Vector3(-5,11,77), new Vector3(22,3,10), new Vector3(0,27,10), graphite);
        Box("Distant horizontal blade", root, new Vector3(19,-12,89), new Vector3(36,4,4), slate);
        for (int i = 0; i < 5; i++)
        {
            float x = i % 2 == 0 ? -21-i*2 : 25+i*2;
            Monolith(root, "Depth strata", new Vector3(x,-18-i*4,18+i*16), new Vector3(25,3,9+i),
                new Vector3(4,17+i*13,8), i % 2 == 0 ? graphite : basalt);
        }
        Point("Open sky bounce", root, new Vector3(3,10,27), new Color(.98f,.97f,.96f), 1.9f, 39);
    }

    static void MakeCollapse(Transform root)
    {
        Monolith(root, "Red transept canopy", new Vector3(23,11,88), new Vector3(51,5,6), new Vector3(1,12,0), basalt);
        Monolith(root, "Void wedge", new Vector3(21,-16,99), new Vector3(40,7,12), new Vector3(0,-8,14), graphite);
        Monolith(root, "Suspended shear plate", new Vector3(39,10,110), new Vector3(7,20,16), new Vector3(8,-20,19), basalt);
        Box("Direction signal east", root, new Vector3(9.5f,2.2f,89.5f), new Vector3(11,.13f,.14f), red);
        Box("Direction signal north", root, new Vector3(60.5f,2.7f,102.7f), new Vector3(.14f,.13f,12), red);
        for (int i = 0; i < 3; i++)
        {
            Monolith(root, "Folded black wall", new Vector3(65+i*2,-5,107+i*8), new Vector3(5,34,7),
                new Vector3(i*8,19+i*17,-14), i%2==0 ? basalt : graphite);
            Box("Red incision", root, new Vector3(63+i*1.8f,4+i*.6f,106+i*8), new Vector3(.095f,7,.12f), red);
        }
        Monolith(root, "Fissure plate", new Vector3(45,-2,118), new Vector3(7,23,14), new Vector3(-10,-26,22), basalt);
        Monolith(root, "Refuge backing", new Vector3(44,3,143), new Vector3(6,17,16), new Vector3(0,-18,0), slate);
        Point("Transfer red bounce", root, new Vector3(33,2.5f,93), new Color(1,.038f,.018f), 5.6f, 21);
    }

    static void MakeAscension(Transform root)
    {
        Monolith(root, "Low inverted mass", new Vector3(68,-14,155), new Vector3(13,49,12), new Vector3(16,20,16), slate);
        Monolith(root, "Lift west obelisk", new Vector3(42,1,158), new Vector3(5,38,8), new Vector3(0,-13,-11), graphite);
        Monolith(root, "Suspended horizontal crown", new Vector3(67,17,183), new Vector3(14,5,27), new Vector3(0,24,-8), ash);
        Monolith(root, "Ascent slate shard", new Vector3(33,3,192), new Vector3(11,35,8), new Vector3(16,38,12), slate);
        Monolith(root, "Sunken platform", new Vector3(69,-4,207), new Vector3(14,3,24), new Vector3(0,22,4), ash);
        Monolith(root, "Axial left wing", new Vector3(37,12,226), new Vector3(6,30,15), new Vector3(0,-17,-9), ash);
        Monolith(root, "Axial right wing", new Vector3(61,9,230), new Vector3(9,23,24), new Vector3(0,21,13), slate);
        Monolith(root, "Cantilever over light court", new Vector3(47,17,227), new Vector3(27,3,8), new Vector3(0,19,7), ash);
        Box("Left luminous rib", root, new Vector3(42.7f,11.4f,232), new Vector3(.18f,10.6f,.15f), white);
        Box("Right luminous rib", root, new Vector3(53.3f,11.4f,232), new Vector3(.18f,10.6f,.15f), white);
        Box("Recess backing", root, new Vector3(48,11.25f,234.1f), new Vector3(10.6f,10.3f,.28f), basalt);
        Box("White breach", root, new Vector3(48,11.25f,233.8f), new Vector3(3.1f,10.3f,.1f), white);
        Box("Inner light blade", root, new Vector3(44.6f,9.1f,232.75f), new Vector3(.11f,5.7f,.16f), white);
        Box("Inner light blade", root, new Vector3(51.4f,7.65f,232.75f), new Vector3(.11f,2.8f,.16f), white);
        Box("Sill of light", root, new Vector3(48,6.075f,231.3f), new Vector3(11,.05f,.18f), white);
        Point("Ascension bounce", root, new Vector3(52,8,182), new Color(.97f,.96f,.95f), 3.4f, 34);
        Point("White source spill", root, new Vector3(48,10.5f,230.7f), new Color(1,.995f,.99f), 12f, 26);
    }

    static void Monolith(Transform parent, string name, Vector3 at, Vector3 size, Vector3 rotation, Material material)
    {
        Box(name, parent, at, size, material).transform.localRotation = Quaternion.Euler(rotation);
    }

    static void Bloom()
    {
        const string path = "Assets/Materials/Atmosphere.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var effect = profile.Add<Bloom>(true);
            AssetDatabase.AddObjectToAsset(effect, profile);
        }
        if (profile.TryGet<Bloom>(out var bloom))
        {
            bloom.threshold.Override(.95f);
            bloom.intensity.Override(.62f);
            bloom.scatter.Override(.87f);
            EditorUtility.SetDirty(bloom);
        }
        if (!profile.TryGet<Tonemapping>(out var tonemapping))
        {
            tonemapping = profile.Add<Tonemapping>(true);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);
        }
        tonemapping.mode.Override(TonemappingMode.Neutral);
        EditorUtility.SetDirty(tonemapping);
        var volume = new GameObject("Atmosphere").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }
}
