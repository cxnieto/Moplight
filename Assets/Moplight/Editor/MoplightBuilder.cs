using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class MoplightBuilder
{
    const string Root = "Assets/Moplight", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Diner.unity";

    static readonly Color Pink = new(1f, 0.3f, 0.55f), Cyan = new(0.12f, 0.78f, 0.85f), Cream = new(1f, 0.96f, 0.9f), Ink = new(0.1f, 0.08f, 0.16f),
        Red = new(0.86f, 0.18f, 0.24f), Mint = new(0.55f, 0.88f, 0.78f), Chrome = new(0.82f, 0.84f, 0.88f), Wood = new(0.62f, 0.4f, 0.26f),
        Teal = new(0.12f, 0.55f, 0.62f), Skin = new(1f, 0.8f, 0.66f), Coffee = new(0.36f, 0.2f, 0.1f), Sun = new(1f, 0.82f, 0.3f);

    static Shader lit;
    static readonly Dictionary<string, Material> mats = new();
    static readonly List<Chore> chores = new();
    static readonly List<Dropoff> dropoffs = new();
    static Transform world;

    [MenuItem("Moplight/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        lit = Shader.Find("Universal Render Pipeline/Lit");
        mats.Clear();
        chores.Clear();
        dropoffs.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ParticleMaterials();
        Environment();
        world = new GameObject("Diner").transform;
        Room();
        Counter();
        Kitchen();
        Booths();
        Tables();
        Spills();
        Trash();
        Decor();
        var janitor = BuildJanitor();
        var spawn = new GameObject("Spawn").transform;
        spawn.SetPositionAndRotation(new Vector3(5.6f, 0f, 1.2f), Quaternion.Euler(0f, 200f, 0f));

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.fieldOfView = 42f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.03f, 0.1f);
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var follow = cam.gameObject.AddComponent<CamFollow>();
        follow.target = janitor.transform;
        follow.offset = new Vector3(0f, 10.5f, -7.6f);
        follow.minXZ = new Vector2(-3.6f, -3.4f);
        follow.maxXZ = new Vector2(3.6f, 1.6f);
        cam.transform.position = follow.offset * 1.35f;
        cam.transform.rotation = Quaternion.LookRotation(-follow.offset.normalized);

        var game = new GameObject("Moplight").AddComponent<ShiftGame>();
        game.janitor = janitor;
        game.cameraRig = follow;
        game.chores = chores.ToArray();
        game.dropoffs = dropoffs.ToArray();
        game.spawn = spawn;
        janitor.transform.position = spawn.position;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Moplight";
        PlayerSettings.bundleVersion = "1.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log($"Moplight: diner built with {chores.Count} chore spots. Press Play.");
    }

    [MenuItem("Moplight/Build Windows", priority = 20)]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Moplight.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Moplight build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path[..i], path[(i + 1)..]);
    }

    static void ImportArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = importer.assetPath.EndsWith("sign.png");
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static Texture2D Tex(string name, int w, int h, Func<int, int, Color> f, FilterMode filter = FilterMode.Trilinear)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = filter, anisoLevel = 8 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(true);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Material Mat(string name, Color color, float smooth = 0.4f, Texture2D tex = null, Vector2? tiling = null, Color? emission = null, float metallic = 0f, Texture2D emissionMap = null)
    {
        if (mats.TryGetValue(name, out var existing)) return existing;
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        if (tex)
        {
            m.SetTexture("_BaseMap", tex);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (emissionMap) m.SetTexture("_EmissionMap", emissionMap);
        }
        AssetDatabase.CreateAsset(m, $"{Gen}/M_{name}.mat");
        mats[name] = m;
        return m;
    }

    static Material Neon(string name, Color c) => Mat(name, Color.black, 0.5f, null, null, c * 3f);

    static void ParticleMaterials()
    {
        Folder(Root + "/Resources/FX");
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        foreach (var (name, tex) in new[] { ("M_Soft", "soft_dot"), ("M_Star", "star") })
        {
            var m = new Material(shader) { name = name };
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            string path = $"{Root}/Resources/FX/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }
    }

    static void Environment()
    {
        var moon = new GameObject("Moonlight").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.62f, 0.6f, 1f);
        moon.intensity = 0.5f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.6f;
        moon.transform.rotation = Quaternion.Euler(60f, 25f, 0f);
        RenderSettings.sun = moon;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.36f, 0.6f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.28f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.12f, 0.2f);
        RenderSettings.fog = false;

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + "/MoplightProfile.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.65f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.55f);
        color.saturation.Override(14f);
        color.contrast.Override(10f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.45f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        vol.sharedProfile = profile;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    static void Blocker(Transform parent, Vector3 center, Vector3 size)
    {
        var b = Group("Blocker", parent, Vector3.zero).gameObject.AddComponent<BoxCollider>();
        b.center = center;
        b.size = size;
    }

    static void PointLight(Vector3 at, Color c, float intensity, float range)
    {
        var l = new GameObject("Lamp Light").AddComponent<Light>();
        l.transform.SetParent(world, false);
        l.transform.localPosition = at;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    static void Room()
    {
        var checker = Tex("T_Checker", 64, 64, (x, y) => ((x / 32) + (y / 32)) % 2 == 0 ? new Color(0.95f, 0.93f, 0.9f) : new Color(0.14f, 0.12f, 0.18f), FilterMode.Bilinear);
        var floor = Part(PrimitiveType.Cube, "Floor", world, new Vector3(0f, -0.05f, 0f), new Vector3(18f, 0.1f, 12f), Mat("Floor", Color.white, 0.55f, checker, new Vector2(9f, 6f)), keepCollider: true);
        floor.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Part(PrimitiveType.Cube, "Street", world, new Vector3(0f, -0.2f, -14f), new Vector3(60f, 0.1f, 16f), Mat("Street", new Color(0.12f, 0.1f, 0.16f), 0.6f));
        Part(PrimitiveType.Cube, "Sidewalk", world, new Vector3(0f, -0.1f, -7.6f), new Vector3(60f, 0.1f, 2.4f), Mat("Sidewalk", new Color(0.32f, 0.3f, 0.38f), 0.3f));
        for (int i = 0; i < 8; i++)
            Part(PrimitiveType.Cube, "Lane", world, new Vector3(-21f + i * 6f, -0.14f, -13f), new Vector3(2.4f, 0.02f, 0.25f), Mat("Lane", new Color(0.9f, 0.8f, 0.4f), 0.3f));
        Part(PrimitiveType.Cube, "Curb", world, new Vector3(0f, -0.08f, -6.3f), new Vector3(19f, 0.16f, 0.5f), Mat("Curb", new Color(0.4f, 0.38f, 0.45f), 0.2f));

        var wainscot = Mat("Wainscot", Red, 0.5f);
        var wall = Mat("Wall", new Color(0.98f, 0.92f, 0.82f), 0.25f);
        Part(PrimitiveType.Cube, "Back Wall", world, new Vector3(0f, 1.8f, 6.1f), new Vector3(18.4f, 3.6f, 0.2f), wall, keepCollider: true);
        Part(PrimitiveType.Cube, "Back Trim", world, new Vector3(0f, 0.55f, 5.98f), new Vector3(18.4f, 1.1f, 0.06f), wainscot);
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, side < 0 ? "Left Wall" : "Right Wall", world, new Vector3(side * 9.1f, 1.8f, 0f), new Vector3(0.2f, 3.6f, 12.4f), wall, keepCollider: true);
            Part(PrimitiveType.Cube, "Side Trim", world, new Vector3(side * 8.98f, 0.55f, 0f), new Vector3(0.06f, 1.1f, 12.2f), wainscot);
            Part(PrimitiveType.Cube, "Neon Strip", world, new Vector3(side * 8.96f, 3.3f, 0f), new Vector3(0.05f, 0.08f, 12f), Neon(side < 0 ? "NeonCyan" : "NeonPink", side < 0 ? Cyan : Pink));
        }
        Part(PrimitiveType.Cube, "Back Neon", world, new Vector3(0f, 3.3f, 5.96f), new Vector3(18f, 0.08f, 0.05f), Neon("NeonPink", Pink));
        Blocker(world, new Vector3(0f, 1f, -6.4f), new Vector3(18.4f, 2f, 0.4f));
        foreach (float x in new[] { -6f, 6f })
            Part(PrimitiveType.Cube, "Front Post", world, new Vector3(x, 0.4f, -6.05f), new Vector3(0.25f, 0.8f, 0.25f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
        Part(PrimitiveType.Cube, "Front Rail", world, new Vector3(0f, 0.8f, -6.05f), new Vector3(18f, 0.08f, 0.08f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));

        var signTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/sign.png");
        Part(PrimitiveType.Quad, "Neon Sign", world, new Vector3(-3.6f, 2.55f, 5.98f), new Vector3(5.2f, 1.3f, 1f), Mat("Sign", Color.white, 0.5f, signTex, null, Color.white * 1.6f, 0f, signTex), new Vector3(0f, 180f, 0f));

        var night = Tex("T_Night", 64, 64, (x, y) =>
        {
            var rng = new System.Random(x * 73 + y * 9173);
            bool star = rng.NextDouble() < 0.02 && y > 20;
            bool frame = x < 2 || y < 2 || x > 61 || y > 61 || (x > 30 && x < 33);
            if (frame) return Chrome;
            return star ? Color.white : Color.Lerp(new Color(0.05f, 0.04f, 0.14f), new Color(0.2f, 0.1f, 0.35f), y / 64f);
        });
        foreach (float z in new[] { -3.8f, -0.6f, 2.6f })
            Part(PrimitiveType.Quad, "Window", world, new Vector3(-8.98f, 2.1f, z), new Vector3(2.4f, 1.5f, 1f), Mat("Window", Color.white, 0.95f, night, null, Color.white * 0.9f, 0f, night), new Vector3(0f, -90f, 0f));

        foreach (var x in new[] { -3.6f, 0.2f, 4f })
        {
            PointLight(new Vector3(x, 2.6f, -2.2f), new Color(1f, 0.78f, 0.55f), 5f, 6.5f);
            Part(PrimitiveType.Cylinder, "Shade", world, new Vector3(x, 3.1f, -2.2f), new Vector3(0.6f, 0.06f, 0.6f), Neon("Bulb", new Color(1f, 0.8f, 0.5f)));
        }
        PointLight(new Vector3(-3.6f, 2.6f, 3.4f), new Color(1f, 0.6f, 0.8f), 4f, 6f);
        PointLight(new Vector3(-7.2f, 2.4f, -1.2f), new Color(0.5f, 0.85f, 1f), 3f, 6f);
        PointLight(new Vector3(5.4f, 2.6f, 3.6f), new Color(0.9f, 0.95f, 1f), 4f, 6f);
        PointLight(new Vector3(6f, 2.4f, -3.2f), new Color(1f, 0.5f, 0.85f), 3f, 6f);
    }

    static void Counter()
    {
        var g = Group("Counter", world, new Vector3(-3.85f, 0f, 4.3f));
        Part(PrimitiveType.Cube, "Front", g, new Vector3(0f, 0.5f, 0f), new Vector3(8.7f, 1f, 1f), Mat("Mint", Mint, 0.4f), keepCollider: true);
        Part(PrimitiveType.Cube, "Top", g, new Vector3(0f, 1.05f, 0f), new Vector3(8.9f, 0.1f, 1.2f), Mat("CounterTop", Cream, 0.8f));
        Part(PrimitiveType.Cube, "Kick", g, new Vector3(0f, 0.06f, -0.45f), new Vector3(8.7f, 0.12f, 0.12f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
        Part(PrimitiveType.Cylinder, "Pie Stand", g, new Vector3(-2.6f, 1.2f, 0.1f), new Vector3(0.6f, 0.04f, 0.6f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
        Part(PrimitiveType.Sphere, "Pie Dome", g, new Vector3(-2.6f, 1.25f, 0.1f), new Vector3(0.6f, 0.5f, 0.6f), Mat("Glass", new Color(0.8f, 0.95f, 1f), 0.8f));
        Part(PrimitiveType.Cube, "Register", g, new Vector3(3.3f, 1.3f, 0.1f), new Vector3(0.6f, 0.4f, 0.5f), Mat("Register", new Color(0.3f, 0.32f, 0.4f), 0.6f));
        Part(PrimitiveType.Cube, "Shelf", world, new Vector3(-3.85f, 1.6f, 5.85f), new Vector3(7f, 0.08f, 0.3f), Mat("Wood", Wood, 0.4f));
        for (int i = 0; i < 9; i++)
            Part(PrimitiveType.Cylinder, "Jar", world, new Vector3(-7f + i * 0.8f, 1.82f, 5.85f), new Vector3(0.25f, 0.2f, 0.25f), Mat($"Jar{i % 3}", i % 3 == 0 ? Pink : i % 3 == 1 ? Cyan : Sun, 0.8f));
        for (int i = 0; i < 5; i++)
        {
            var s = Group("Stool", world, new Vector3(-7.2f + i * 1.8f, 0f, 3.25f));
            Part(PrimitiveType.Cylinder, "Seat", s, new Vector3(0f, 0.72f, 0f), new Vector3(0.6f, 0.08f, 0.6f), Mat("Vinyl", Red, 0.7f));
            Part(PrimitiveType.Cylinder, "Pole", s, new Vector3(0f, 0.36f, 0f), new Vector3(0.1f, 0.36f, 0.1f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
            Part(PrimitiveType.Cylinder, "Foot", s, new Vector3(0f, 0.02f, 0f), new Vector3(0.45f, 0.02f, 0.45f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
            Blocker(s, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 1f, 0.5f));
        }
    }

    static void Kitchen()
    {
        var steel = Mat("Steel", new Color(0.78f, 0.8f, 0.84f), 0.6f, null, null, null, 0.2f);
        var sink = Group("Sink", world, new Vector3(5.4f, 0f, 5.3f));
        Part(PrimitiveType.Cube, "Cabinet", sink, new Vector3(0f, 0.5f, 0f), new Vector3(2.6f, 1f, 1.3f), steel, keepCollider: true);
        Part(PrimitiveType.Cube, "Basin", sink, new Vector3(0f, 1.0f, 0f), new Vector3(1.4f, 0.06f, 0.8f), Mat("Water", new Color(0.4f, 0.75f, 0.9f), 0.95f));
        Part(PrimitiveType.Cylinder, "Tap", sink, new Vector3(0f, 1.3f, 0.45f), new Vector3(0.08f, 0.3f, 0.08f), steel);
        Part(PrimitiveType.Sphere, "Suds", sink, new Vector3(-0.3f, 1.05f, 0f), new Vector3(0.6f, 0.2f, 0.4f), Mat("Suds", Color.white, 0.6f));
        var d = Group("Dish Dropoff", world, new Vector3(5.4f, 0f, 4.3f)).gameObject.AddComponent<Dropoff>();
        d.accepts = ChoreKind.Dishes;
        d.verb = "WASH DISHES";
        dropoffs.Add(d);

        Part(PrimitiveType.Cube, "Stove", world, new Vector3(2.9f, 0.5f, 5.3f), new Vector3(1.8f, 1f, 1.3f), steel, keepCollider: true);
        for (int i = 0; i < 2; i++)
            Part(PrimitiveType.Cylinder, "Burner", world, new Vector3(2.5f + i * 0.8f, 1.02f, 5.3f), new Vector3(0.5f, 0.02f, 0.5f), Mat("Burner", Ink, 0.4f));
        Part(PrimitiveType.Cube, "Fridge", world, new Vector3(7.9f, 1.1f, 5.3f), new Vector3(1.6f, 2.2f, 1.2f), Mat("Fridge", new Color(0.9f, 0.95f, 0.98f), 0.7f), keepCollider: true);
        Part(PrimitiveType.Cube, "Handle", world, new Vector3(7.3f, 1.2f, 4.68f), new Vector3(0.06f, 0.8f, 0.06f), steel);

        Part(PrimitiveType.Cube, "Back Door", world, new Vector3(8.96f, 1.1f, 1.2f), new Vector3(0.08f, 2.2f, 1.3f), Mat("Door", new Color(0.3f, 0.5f, 0.55f), 0.4f));
        Part(PrimitiveType.Cube, "Exit Sign", world, new Vector3(8.95f, 2.5f, 1.2f), new Vector3(0.05f, 0.25f, 0.7f), Neon("Exit", new Color(0.2f, 1f, 0.4f)));
        var bin = Group("Trash Bin", world, new Vector3(8.1f, 0f, -0.9f));
        Part(PrimitiveType.Cube, "Body", bin, new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 1.2f, 1.6f), Mat("Bin", new Color(0.2f, 0.55f, 0.3f), 0.4f), keepCollider: true);
        Part(PrimitiveType.Cube, "Lid", bin, new Vector3(-0.1f, 1.25f, 0f), new Vector3(1.3f, 0.1f, 1.7f), Mat("BinLid", new Color(0.15f, 0.4f, 0.22f), 0.4f), new Vector3(0f, 0f, 8f));
        var t = Group("Trash Dropoff", world, new Vector3(7.2f, 0f, -0.9f)).gameObject.AddComponent<Dropoff>();
        t.accepts = ChoreKind.Trash;
        t.verb = "TOSS TRASH";
        dropoffs.Add(t);
    }

    static Chore AddChore(ChoreKind kind, Transform parent, Vector3 at, GameObject mess)
    {
        var anchor = Group($"Chore {kind}", parent, at);
        var c = anchor.gameObject.AddComponent<Chore>();
        c.kind = kind;
        c.mess = mess;
        c.marker = Marker(anchor, kind);
        chores.Add(c);
        return c;
    }

    static Transform Marker(Transform anchor, ChoreKind kind)
    {
        var color = kind switch
        {
            ChoreKind.Wipe => Cyan,
            ChoreKind.Mop => new Color(1f, 0.6f, 0.2f),
            ChoreKind.Dishes => Color.white,
            ChoreKind.Trash => new Color(0.4f, 1f, 0.5f),
            _ => Pink
        };
        var m = Part(PrimitiveType.Cube, "Marker", anchor, new Vector3(0f, kind == ChoreKind.Mop ? 0.9f : kind == ChoreKind.Chair ? 1.4f : 1.55f, 0f), Vector3.one * 0.2f, Neon($"Marker{kind}", color), new Vector3(45f, 0f, 45f));
        m.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return m.transform;
    }

    static GameObject Dirt(Transform parent, Vector3 top, float spread)
    {
        var g = Group("Dirt", parent, top);
        var rng = new System.Random(parent.GetInstanceID());
        for (int i = 0; i < 4; i++)
        {
            float a = (float)rng.NextDouble() * 6.28f, r = (float)rng.NextDouble() * spread;
            Part(PrimitiveType.Cylinder, "Smudge", g, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(0.34f + (float)rng.NextDouble() * 0.22f, 0.006f, 0.28f), Mat("Smudge", new Color(0.45f, 0.25f, 0.1f), 0.5f));
        }
        Part(PrimitiveType.Cube, "Crumbs", g, new Vector3(spread * 0.3f, 0.01f, -spread * 0.2f), new Vector3(0.1f, 0.03f, 0.08f), Mat("Crumb", new Color(0.85f, 0.65f, 0.35f)));
        return g.gameObject;
    }

    static GameObject Plates(Transform parent, Vector3 at)
    {
        var g = Group("Plates", parent, at);
        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Cylinder, "Plate", g, new Vector3(0f, 0.025f + i * 0.05f, 0f), new Vector3(0.42f, 0.02f, 0.42f), Mat("Plate", Color.white, 0.8f));
        Part(PrimitiveType.Cylinder, "Mug", g, new Vector3(0.32f, 0.1f, 0.1f), new Vector3(0.16f, 0.1f, 0.16f), Mat("Mug", Pink, 0.7f));
        Part(PrimitiveType.Sphere, "Leftovers", g, new Vector3(0f, 0.16f, 0f), new Vector3(0.18f, 0.06f, 0.14f), Mat("Crumb", new Color(0.85f, 0.65f, 0.35f)));
        return g.gameObject;
    }

    static void Booths()
    {
        foreach (float z in new[] { -4.2f, -1.2f, 1.8f })
        {
            var b = Group("Booth", world, new Vector3(-7.8f, 0f, z));
            Part(PrimitiveType.Cube, "Table", b, new Vector3(0f, 0.75f, 0f), new Vector3(1.6f, 0.08f, 1f), Mat("BoothTable", new Color(0.95f, 0.95f, 0.98f), 0.8f));
            Part(PrimitiveType.Cube, "Leg", b, new Vector3(0f, 0.37f, 0f), new Vector3(0.12f, 0.74f, 0.12f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
            Blocker(b, new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1f, 1f));
            foreach (float side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Cube, "Bench", b, new Vector3(0f, 0.25f, side * 0.95f), new Vector3(1.6f, 0.5f, 0.6f), Mat("Vinyl", Red, 0.7f), keepCollider: true);
                Part(PrimitiveType.Cube, "Back", b, new Vector3(0f, 0.75f, side * 1.2f), new Vector3(1.6f, 1f, 0.2f), Mat("Vinyl", Red, 0.7f), keepCollider: true);
            }
            AddChore(ChoreKind.Wipe, b, new Vector3(0.3f, 0f, 0f), Dirt(b, new Vector3(0.2f, 0.8f, 0f), 0.35f));
            AddChore(ChoreKind.Dishes, b, new Vector3(0.5f, 0f, 0.1f), Plates(b, new Vector3(-0.3f, 0.79f, 0.1f)));
        }
    }

    static void Tables()
    {
        int index = 0;
        foreach (float z in new[] { -3.8f, -0.8f })
            foreach (float x in new[] { -3.6f, 0.2f, 4f })
            {
                var t = Group($"Table {++index}", world, new Vector3(x, 0f, z));
                Part(PrimitiveType.Cylinder, "Top", t, new Vector3(0f, 0.78f, 0f), new Vector3(1.5f, 0.04f, 1.5f), Mat("TableTop", new Color(0.95f, 0.95f, 0.98f), 0.85f));
                Part(PrimitiveType.Cylinder, "Edge", t, new Vector3(0f, 0.74f, 0f), new Vector3(1.54f, 0.03f, 1.54f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
                Part(PrimitiveType.Cylinder, "Pole", t, new Vector3(0f, 0.38f, 0f), new Vector3(0.12f, 0.38f, 0.12f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
                Part(PrimitiveType.Cylinder, "Base", t, new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.02f, 0.7f), Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f));
                Blocker(t, new Vector3(0f, 0.5f, 0f), new Vector3(1.05f, 1f, 1.05f));
                AddChore(ChoreKind.Wipe, t, Vector3.zero, Dirt(t, new Vector3(0f, 0.81f, 0f), 0.4f));
                AddChore(ChoreKind.Dishes, t, new Vector3(0.1f, 0f, 0.1f), Plates(t, new Vector3(0.25f, 0.8f, 0.2f)));
                foreach (float side in new[] { -1f, 1f })
                {
                    var chair = Group("Chair", t, Vector3.zero);
                    var seatMat = Mat("Vinyl", Red, 0.7f);
                    var chrome = Mat("Chrome", Chrome, 0.65f, null, null, null, 0.25f);
                    Part(PrimitiveType.Cube, "Seat", chair, new Vector3(0f, 0.46f, 0f), new Vector3(0.55f, 0.08f, 0.55f), seatMat);
                    Part(PrimitiveType.Cube, "Back", chair, new Vector3(0f, 0.8f, 0.25f), new Vector3(0.55f, 0.6f, 0.06f), seatMat);
                    foreach (var (lx, lz) in new[] { (-0.22f, -0.22f), (0.22f, -0.22f), (-0.22f, 0.22f), (0.22f, 0.22f) })
                        Part(PrimitiveType.Cylinder, "Leg", chair, new Vector3(lx, 0.22f, lz), new Vector3(0.05f, 0.22f, 0.05f), chrome);
                    var col = chair.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 0.5f, 0f);
                    col.size = new Vector3(0.55f, 1f, 0.55f);
                    float yaw = side < 0 ? 90f : -90f;
                    var c = AddChore(ChoreKind.Chair, t, new Vector3(side * 1.15f, 0f, 0f), null);
                    c.chair = chair;
                    c.downPosition = new Vector3(side * 1.15f, 0f, 0f);
                    c.downEuler = new Vector3(0f, yaw, 0f);
                    c.upPosition = new Vector3(side * 0.32f, 1.33f, 0f);
                    c.upEuler = new Vector3(180f, yaw, 0f);
                    chair.localPosition = c.upPosition;
                    chair.localRotation = Quaternion.Euler(c.upEuler);
                }
            }
    }

    static void Spills()
    {
        var spill = Mat("Spill", new Color(0.62f, 0.36f, 0.16f), 0.75f, null, null, new Color(0.08f, 0.04f, 0.02f));
        var soda = Mat("Soda", new Color(0.95f, 0.5f, 0.2f), 0.75f, null, null, new Color(0.12f, 0.05f, 0.02f));
        int i = 0;
        foreach (var at in new[] { new Vector3(-1.7f, 0f, -2.3f), new Vector3(2.1f, 0f, -2.3f), new Vector3(-5.6f, 0f, 0.3f), new Vector3(2.2f, 0f, 2.1f), new Vector3(6f, 0f, -3.8f), new Vector3(-5.3f, 0f, -5f), new Vector3(-1.6f, 0f, 1.6f) })
        {
            var g = Group("Spill", world, at, i * 47f);
            var mess = Group("Puddle", g, Vector3.zero);
            Part(PrimitiveType.Cylinder, "Pool", mess, new Vector3(0f, 0.005f, 0f), new Vector3(1.3f, 0.005f, 0.9f), i % 2 == 0 ? spill : soda);
            Part(PrimitiveType.Cylinder, "Drop", mess, new Vector3(0.75f, 0.005f, 0.2f), new Vector3(0.35f, 0.005f, 0.3f), i % 2 == 0 ? spill : soda);
            Part(PrimitiveType.Cylinder, "Drop", mess, new Vector3(-0.6f, 0.005f, -0.35f), new Vector3(0.25f, 0.005f, 0.2f), i % 2 == 0 ? spill : soda);
            var c = g.gameObject.AddComponent<Chore>();
            c.kind = ChoreKind.Mop;
            c.mess = mess.gameObject;
            c.marker = Marker(g, ChoreKind.Mop);
            chores.Add(c);
            i++;
        }
    }

    static void Trash()
    {
        var bag = Mat("Bag", new Color(0.2f, 0.2f, 0.26f), 0.6f);
        foreach (var at in new[] { new Vector3(-8.3f, 0f, -5.4f), new Vector3(6.6f, 0f, -5.3f), new Vector3(-0.4f, 0f, 2.6f), new Vector3(3.6f, 0f, 3.4f), new Vector3(-6.1f, 0f, 2.5f) })
        {
            var g = Group("Trash", world, at);
            var mess = Group("Bag", g, Vector3.zero);
            Part(PrimitiveType.Sphere, "Sack", mess, new Vector3(0f, 0.38f, 0f), new Vector3(0.7f, 0.75f, 0.65f), bag);
            Part(PrimitiveType.Sphere, "Knot", mess, new Vector3(0f, 0.8f, 0f), new Vector3(0.2f, 0.18f, 0.2f), bag);
            Part(PrimitiveType.Cube, "Tie", mess, new Vector3(0f, 0.78f, 0f), new Vector3(0.24f, 0.05f, 0.05f), Mat("Tie", Sun, 0.5f));
            var c = g.gameObject.AddComponent<Chore>();
            c.kind = ChoreKind.Trash;
            c.mess = mess.gameObject;
            c.marker = Marker(g, ChoreKind.Trash);
            chores.Add(c);
        }
    }

    static void Decor()
    {
        var juke = Group("Jukebox", world, new Vector3(8.3f, 0f, -4.4f), -90f);
        Part(PrimitiveType.Cube, "Cabinet", juke, new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 0.7f), Mat("Juke", Wood, 0.6f), keepCollider: true);
        Part(PrimitiveType.Cylinder, "Arch", juke, new Vector3(0f, 1.6f, 0f), new Vector3(1.2f, 0.35f, 0.7f), Neon("NeonCyan", Cyan), new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cube, "Glow", juke, new Vector3(0f, 0.9f, -0.36f), new Vector3(0.9f, 0.6f, 0.02f), Neon("NeonPink", Pink));
        foreach (var at in new[] { new Vector3(-8.4f, 0f, 4.8f), new Vector3(8.3f, 0f, 3.2f), new Vector3(-8.4f, 0f, -5.6f) })
        {
            var p = Group("Plant", world, at);
            Part(PrimitiveType.Cylinder, "Pot", p, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.3f, 0.6f), Mat("Pot", new Color(0.85f, 0.45f, 0.3f), 0.3f), keepCollider: true);
            for (int i = 0; i < 5; i++)
                Part(PrimitiveType.Sphere, "Leaf", p, new Vector3(Mathf.Cos(i * 1.26f) * 0.25f, 0.85f + (i % 2) * 0.2f, Mathf.Sin(i * 1.26f) * 0.25f), new Vector3(0.35f, 0.6f, 0.35f), Mat("Leaf", new Color(0.3f, 0.66f, 0.38f), 0.3f), new Vector3(i * 9f, 0f, i * 14f));
        }
        var mat = Mat("Mat", new Color(0.3f, 0.2f, 0.45f), 0.1f);
        Part(PrimitiveType.Cube, "Door Mat", world, new Vector3(0f, 0.005f, -5.5f), new Vector3(2.4f, 0.01f, 0.9f), mat);
    }

    static Janitor BuildJanitor()
    {
        var root = new GameObject("Janitor");
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.5f;
        cc.radius = 0.38f;
        cc.center = new Vector3(0f, 0.75f, 0f);
        cc.stepOffset = 0.1f;
        var body = Group("Body", root.transform, Vector3.zero);
        var overalls = Mat("Overalls", Teal, 0.4f);
        Part(PrimitiveType.Capsule, "Torso", body, new Vector3(0f, 0.62f, 0f), new Vector3(0.72f, 0.5f, 0.6f), overalls);
        Part(PrimitiveType.Cube, "Bib", body, new Vector3(0f, 0.75f, 0.28f), new Vector3(0.36f, 0.3f, 0.05f), Mat("Bib", new Color(0.1f, 0.42f, 0.48f), 0.4f));
        Part(PrimitiveType.Sphere, "Head", body, new Vector3(0f, 1.24f, 0f), Vector3.one * 0.56f, Mat("Skin", Skin, 0.4f));
        Part(PrimitiveType.Cylinder, "Cap", body, new Vector3(0f, 1.46f, 0f), new Vector3(0.58f, 0.09f, 0.58f), Mat("Cap", Pink, 0.5f));
        Part(PrimitiveType.Cube, "Brim", body, new Vector3(0f, 1.42f, 0.3f), new Vector3(0.42f, 0.04f, 0.28f), Mat("Cap", Pink, 0.5f));
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Sphere, "Eye", body, new Vector3(side * 0.11f, 1.27f, 0.26f), Vector3.one * 0.08f, Mat("Ink", Ink, 0.8f));
            Part(PrimitiveType.Capsule, "Arm", body, new Vector3(side * 0.42f, 0.7f, 0.05f), new Vector3(0.18f, 0.25f, 0.18f), overalls, new Vector3(0f, 0f, side * 14f));
            Part(PrimitiveType.Sphere, "Hand", body, new Vector3(side * 0.48f, 0.46f, 0.08f), Vector3.one * 0.16f, Mat("Skin", Skin, 0.4f));
            Part(PrimitiveType.Capsule, "Leg", body, new Vector3(side * 0.16f, 0.2f, 0f), new Vector3(0.2f, 0.2f, 0.2f), Mat("Boot", Ink, 0.5f));
        }
        Part(PrimitiveType.Sphere, "Nose", body, new Vector3(0f, 1.2f, 0.29f), Vector3.one * 0.09f, Mat("Nose", new Color(1f, 0.6f, 0.55f), 0.4f));
        Part(PrimitiveType.Cylinder, "Mop Stick", body, new Vector3(0.55f, 0.75f, 0.15f), new Vector3(0.05f, 0.7f, 0.05f), Mat("Wood", Wood, 0.4f), new Vector3(12f, 0f, -10f));
        Part(PrimitiveType.Cube, "Mop Head", body, new Vector3(0.66f, 0.06f, 0.3f), new Vector3(0.36f, 0.1f, 0.2f), Mat("MopHead", new Color(0.92f, 0.92f, 1f), 0.2f));
        var janitor = root.AddComponent<Janitor>();
        janitor.body = body;
        var dishes = Group("Carry Dishes", root.transform, new Vector3(0f, 1.75f, 0f));
        Plates(dishes, Vector3.zero);
        var trash = Group("Carry Trash", root.transform, new Vector3(0f, 1.6f, 0f));
        Part(PrimitiveType.Sphere, "Sack", trash, new Vector3(0f, 0.35f, 0f), new Vector3(0.65f, 0.7f, 0.6f), Mat("Bag", new Color(0.2f, 0.2f, 0.26f), 0.6f));
        janitor.carryDishes = dishes;
        janitor.carryTrash = trash;
        return janitor;
    }
}
