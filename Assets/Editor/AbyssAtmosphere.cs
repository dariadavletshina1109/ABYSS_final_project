using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class AbyssBuilder
{
    static void ShapeLight()
    {
        var atmosphere = Group("06  Light and scattering");
        var descent = Node("Descent atmospherics", atmosphere, Vector3.zero).transform;
        var collapse = Node("Collapse atmospherics", atmosphere, Vector3.zero).transform;
        var ascension = Node("Ascension atmospherics", atmosphere, Vector3.zero).transform;
        var blood = new Color(1f,.024f,.009f);
        var mist = new Color(.49f,.48f,.46f);
        var neutral = new Color(.96f,.95f,.94f);

        Box("Vestibule red slit", descent, new Vector3(3.8f,3.59f,2.4f), new Vector3(.065f,.04f,10.5f), red);
        Point("Vestibule grazing bounce", descent, new Vector3(4f,2.8f,6f), blood, 3.1f, 15);
        Scatter(descent, "Graphite haze", new Vector3(-14,-6,30), new Vector3(49,22,45), mist, .13f);
        Scatter(descent, "Distant low haze", new Vector3(-9,-8,65), new Vector3(55,23,43), mist, .12f);
        Box("Lower red fissure", descent, new Vector3(-10.7f,-3.2f,24.5f), new Vector3(.12f,16,.2f), red);
        Box("Upper red fissure", descent, new Vector3(-10.3f,7.5f,24.8f), new Vector3(.11f,4.2f,.16f), red);
        Scatter(descent, "Red spill into the rift", new Vector3(-10,-2.8f,23.8f), new Vector3(12,27,14), blood, .20f);
        Point("Rift grazing bounce", descent, new Vector3(-7.7f,1.4f,24.7f), blood, 8.5f, 21);
        Box("Far red incision", descent, new Vector3(13.1f,2.9f,46.2f), new Vector3(.13f,10,.12f), red);
        Scatter(descent, "Far red haze", new Vector3(13,1.9f,45.5f), new Vector3(15,17,18), blood, .20f);

        Box("Transfer ceiling light", collapse, new Vector3(22,6.8f,92.9f), new Vector3(24,.095f,.18f), red);
        Scatter(collapse, "Transfer red mist", new Vector3(22,4.1f,93), new Vector3(31,12,15), blood, .23f);
        Scatter(collapse, "Gallery red mist", new Vector3(60,3.6f,111.5f), new Vector3(11.5f,13,21), blood, .155f);
        Scatter(collapse, "Low gallery haze", new Vector3(51,-3.4f,121), new Vector3(28,10,22), mist, .13f);

        Scatter(ascension, "Ascending mist", new Vector3(48,-1,186), new Vector3(49,18,47), mist, .20f);
        Box("High distant scar", ascension, new Vector3(37,11,194), new Vector3(.13f,13,.16f), red);
        Scatter(ascension, "Scar in mist", new Vector3(37,9.7f,193), new Vector3(14,20,16), blood, .23f);
        Scatter(ascension, "White threshold halo", new Vector3(48,10.5f,230.8f), new Vector3(17,19,15), neutral, .34f);
        Scatter(ascension, "White beam across the court", new Vector3(48,7.8f,224.5f), new Vector3(7.4f,4.4f,15), neutral, .23f);
    }

    static void Scatter(Transform parent, string name, Vector3 at, Vector3 size, Color color, float density)
    {
        const string path = "Assets/Materials/Scattering";
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder("Assets/Materials", "Scattering");
        string assetPath = path + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (!material)
        {
            var shader = Shader.Find("ABYSS/Local Scattering");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Local scattering shader is unavailable.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, assetPath);
        }
        material.SetColor("_LightColor", color);
        material.SetFloat("_Density", density);
        EditorUtility.SetDirty(material);
        var volume = Box(name, parent, at, size, material);
        volume.isStatic = false;
        var renderer = volume.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }
}
