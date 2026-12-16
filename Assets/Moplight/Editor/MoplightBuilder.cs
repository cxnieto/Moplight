using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class MoplightBuilder
{
    const string Root = "Assets/Moplight", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Diner.unity";

    static readonly Color Warm = new(1f, 0.72f, 0.42f), Pink = new(1f, 0.32f, 0.58f), Cyan = new(0.35f, 0.9f, 1f);

    static readonly List<Spot> spots = new();
    static Material palette, shadow, marker;
    static Transform world;

    [MenuItem("Moplight/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        Materials();
        spots.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Environment();
        world = new GameObject("Diner").transform;
        Room();
        Furniture();
        Street();
        Bags();

        var spawn = new GameObject("Spawn").transform;
        spawn.position = new Vector3(5.2f, 0f, 2.2f);
        var crumbs = BuildCrumbs(spawn.position);
        foreach (var d in Object.FindObjectsByType<DoorSwing>(FindObjectsSortMode.None)) d.target = crumbs.transform;

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.05f, 0.14f);
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var rig = cam.gameObject.AddComponent<CamRig>();
        rig.target = crumbs.transform;
        rig.menuFocus = new Vector3(-3f, 0f, 0.2f);
        cam.transform.position = rig.menuFocus + rig.inside;
        cam.transform.rotation = Quaternion.LookRotation(Vector3.up * 0.6f - rig.inside);

        var game = new GameObject("Moplight").AddComponent<ShiftGame>();
        game.crumbs = crumbs;
        game.rig = rig;
        game.spawn = spawn;
        game.sink = BuildSink();
        game.griddle = BuildGriddle();
        game.traffic = BuildTraffic();
        game.spots = spots.ToArray();

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Moplight";
        PlayerSettings.bundleVersion = "2.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log($"Moplight: diner built with {spots.Count} spots. Press Play.");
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
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art", Root + "/Sprites", Root + "/Models" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            bool pixels = importer.assetPath.Contains("/Sprites/") || importer.assetPath.Contains("/Models/");
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = pixels && !importer.assetPath.EndsWith("shadow.png") ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "/Models" }))
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = importer.importAnimation = false;
            importer.SaveAndReimport();
        }
    }

    static void Materials()
    {
        palette = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Palette" };
        palette.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/palette.png"));
        palette.SetFloat("_Smoothness", 0.28f);
        AssetDatabase.CreateAsset(palette, Gen + "/M_Palette.mat");
        shadow = Unlit("M_Shadow", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Sprites/shadow.png"), Color.white, true);
        marker = Unlit("M_Marker", null, new Color(1f, 0.82f, 0.3f) * 1.6f, false);
        Particle("M_Soft", "soft_dot");
        Particle("M_Star", "star");
    }

    static Material Unlit(string name, Texture2D tex, Color color, bool transparent)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        if (transparent) Transparent(m, BlendMode.OneMinusSrcAlpha);
        AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
        return m;
    }

    static void Transparent(Material m, BlendMode dst)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)dst);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static void Particle(string name, string tex)
    {
        string path = $"{Root}/Resources/FX/{name}.mat";
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
        Transparent(m, BlendMode.OneMinusSrcAlpha);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }

    static Transform Put(string model, Transform parent, float x, float z, float yaw = 0f, bool solid = false, float y = 0f, float scale = 1f)
    {
        var root = new GameObject(model).transform;
        root.SetParent(parent, false);
        var mesh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{model}.fbx"));
        mesh.transform.SetParent(root, false);
        mesh.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * mesh.transform.localRotation;
        foreach (var r in mesh.GetComponentsInChildren<Renderer>()) r.sharedMaterial = palette;
        if (solid)
        {
            var bounds = mesh.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = root.InverseTransformPoint(bounds.center);
            box.size = Vector3.Scale(bounds.size, new Vector3(0.94f, 1f, 0.85f));
        }
        root.localPosition = new Vector3(x, y, z);
        root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        root.localScale = Vector3.one * scale;
        return root;
    }

    static void Wall(Vector3 center, Vector3 size)
    {
        var box = new GameObject("Blocker").AddComponent<BoxCollider>();
        box.transform.SetParent(world, false);
        box.center = center;
        box.size = size;
    }

    static void Lamp(Transform parent, Vector3 at, Color color, float intensity, float range)
    {
        var l = new GameObject("Light").AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = at;
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    static void Environment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.33f, 0.56f);
        RenderSettings.ambientEquatorColor = new Color(0.3f, 0.24f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.12f, 0.24f);

        var moon = new GameObject("Moon").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.72f, 0.76f, 1f);
        moon.intensity = 0.75f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.7f;
        moon.transform.rotation = Quaternion.Euler(58f, -28f, 0f);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + "/DinerProfile.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.5f);
        bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.25f);
        color.saturation.Override(12f);
        color.contrast.Override(8f);
        profile.Add<Vignette>(true).intensity.Override(0.28f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        var volume = new GameObject("Global Volume").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    static void Room()
    {
        for (int x = -6; x <= 6; x += 2)
            for (int z = -3; z <= 3; z += 2) Put("Floor", world, x, z);
        for (int x = -6; x <= 4; x += 2) Put(x is -6 or -2 or 2 ? "Window" : "Wall", world, x, 4.1f);
        for (int z = -3; z <= 3; z += 2)
        {
            Put("Wall", world, -7.1f, z, -90f);
            Put("Wall", world, 7.1f, z, 90f);
        }
        var door = Put("Door", world, 6f, 4.1f);
        var hinge = new GameObject("Hinge").transform;
        hinge.SetParent(door, false);
        hinge.localPosition = new Vector3(-0.85f, 0f, 0f);
        Put("DoorLeaf", hinge, 0f, 0f);
        hinge.gameObject.AddComponent<DoorSwing>();

        Wall(new Vector3(0f, -0.5f, 6f), new Vector3(50f, 1f, 30f));
        Wall(new Vector3(-1.1f, 1.5f, 4.1f), new Vector3(12.2f, 3f, 0.3f));
        Wall(new Vector3(7.05f, 1.5f, 4.1f), new Vector3(0.36f, 3f, 0.3f));
        Wall(new Vector3(-7.1f, 1.5f, 0f), new Vector3(0.3f, 3f, 8.4f));
        Wall(new Vector3(7.1f, 1.5f, 0f), new Vector3(0.3f, 3f, 8.4f));
        Wall(new Vector3(0f, 1.5f, -4.1f), new Vector3(14.4f, 3f, 0.3f));
    }

    static Spot MakeSpot(Job job, Vector3 at, float markerHeight, GameObject mess, bool station = false)
    {
        var spot = new GameObject("Spot " + job).AddComponent<Spot>();
        spot.transform.SetParent(world, false);
        spot.transform.position = new Vector3(at.x, 0f, at.z);
        spot.job = job;
        spot.mess = mess;
        spot.station = station;
        var tip = new GameObject("Marker");
        tip.transform.SetParent(spot.transform, false);
        tip.transform.localPosition = new Vector3(0f, markerHeight, 0f);
        tip.AddComponent<MeshFilter>().sharedMesh = MarkerMesh();
        var r = tip.AddComponent<MeshRenderer>();
        r.sharedMaterial = marker;
        r.shadowCastingMode = ShadowCastingMode.Off;
        spot.marker = tip.transform;
        spots.Add(spot);
        return spot;
    }

    static Mesh MarkerMesh()
    {
        const string path = Gen + "/Marker.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        Vector3[] ring = { new(0.16f, 0.12f, 0f), new(0f, 0.12f, 0.16f), new(-0.16f, 0.12f, 0f), new(0f, 0.12f, -0.16f) };
        var v = new List<Vector3>();
        for (int i = 0; i < 4; i++)
        {
            v.AddRange(new[] { ring[i], Vector3.down * 0.2f, ring[(i + 1) % 4] });
            v.AddRange(new[] { ring[(i + 1) % 4], Vector3.up * 0.2f, ring[i] });
        }
        mesh = new Mesh { name = "Marker", vertices = v.ToArray(), triangles = Enumerable.Range(0, v.Count).ToArray() };
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void Table(float x, float z)
    {
        Put("Table", world, x, z, 0f, true);
        MakeSpot(Job.Tidy, new Vector3(x, 0f, z), 1.75f, Put("TableMess", world, x, z, Random.Range(-20f, 20f), false, 0.85f).gameObject);
    }

    static void Furniture()
    {
        Random.InitState(4);
        foreach (float x in new[] { -4.7f, -1.3f })
        {
            Put("Booth", world, x, -1.15f, 0f, true);
            Table(x, -2.25f);
            Put("Pendant", world, x, -2.2f, 0f, false, 2.5f);
            Lamp(world, new Vector3(x, 2.1f, -2.2f), Warm, 3.6f, 6f);
        }
        Table(2.7f, -1.9f);
        Put("Chair", world, 2.7f, -0.95f);
        Put("Chair", world, 2.7f, -2.85f, 180f);
        Put("Pendant", world, 2.7f, -1.9f, 0f, false, 2.5f);
        Lamp(world, new Vector3(2.7f, 2.1f, -1.9f), Warm, 3.6f, 6f);

        foreach (float x in new[] { -5f, -3f, -1f }) Put("Counter", world, x, 1.3f, 0f, true);
        foreach (float x in new[] { -5.5f, -4.3f, -3.1f, -1.9f, -0.7f }) Put("Stool", world, x, 0.45f);
        foreach (float x in new[] { -4.9f, -1.3f })
            MakeSpot(Job.Tidy, new Vector3(x, 0f, 0.8f), 1.95f, Put("TableMess", world, x, 1.25f, 10f, false, 1.05f).gameObject);

        Put("Fridge", world, -6.3f, 3.5f, 0f, true);
        Put("Sink", world, -4.5f, 3.5f, 0f, true);
        Put("Griddle", world, -2.2f, 3.5f, 0f, true);
        Put("MopBucket", world, -0.5f, 3.4f, 0f, true);
        Put("Jukebox", world, 1.6f, 3.55f, 0f, true);
        MakeSpot(Job.Dishes, new Vector3(-4.5f, 0f, 3f), 2f, null, true);
        MakeSpot(Job.Cook, new Vector3(-2.2f, 0f, 3f), 1.9f, null, true);

        Lamp(world, new Vector3(-3.4f, 2.5f, 2.3f), Cyan, 9f, 7f);
        Lamp(world, new Vector3(1.6f, 1.6f, 2.6f), Pink, 6f, 5f);
        Lamp(world, new Vector3(5.4f, 2.5f, 1f), Pink, 7f, 7f);
    }

    static void Bags()
    {
        foreach (var p in new[] { new Vector3(5.8f, 0f, -2.6f), new Vector3(0.7f, 0f, -3.1f), new Vector3(4.6f, 0f, 0.2f), new Vector3(0.9f, 0f, 1.6f), new Vector3(-6.3f, 0f, -0.3f) })
            MakeSpot(Job.Collect, p, 1.25f, Put("TrashBag", world, p.x, p.z, p.x * 40f).gameObject);
    }

    static void Street()
    {
        var street = new GameObject("Street").transform;
        street.SetParent(world, false);
        for (int x = -18; x <= 18; x += 2)
        {
            Put("Sidewalk", street, x, 4.75f);
            Put("Sidewalk", street, x, 9.75f, 180f);
            Put(Mathf.Abs(x) % 6 == 0 ? "Window" : "Wall", street, x, 11f);
        }
        for (int x = -18; x <= 18; x += 4) Put("Street", street, x, 7.25f);
        Put("Dumpster", street, 3f, 10.15f, 0f, true);
        MakeSpot(Job.TakeOut, new Vector3(3f, 0f, 9.4f), 1.9f, null);
        foreach (float x in new[] { -6f, 0.4f, 8.6f }) Put("Lamp", street, x, 10.2f, 0f);
        foreach (float x in new[] { -6f, 0.4f, 8.6f }) Lamp(street, new Vector3(x, 2.8f, 9.4f), Warm, 12f, 7f);
        Wall(new Vector3(0f, 1.5f, 10.8f), new Vector3(40f, 3f, 0.4f));
        Wall(new Vector3(-9f, 1.5f, 7.4f), new Vector3(0.4f, 3f, 8f));
        Wall(new Vector3(10.5f, 1.5f, 7.4f), new Vector3(0.4f, 3f, 8f));
    }

    static Traffic BuildTraffic()
    {
        var t = new GameObject("Traffic").AddComponent<Traffic>();
        t.lanes = new[] { 6.05f, 8.5f };
        t.cars = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            t.cars[i] = Put("Car", t.transform, 0f, 7f, 0f, false, 0f, 0.95f);
            Lamp(t.cars[i], new Vector3(2.6f, 0.7f, 0f), new Color(1f, 0.95f, 0.75f), 2f, 4f);
        }
        return t;
    }

    static Crumbs BuildCrumbs(Vector3 at)
    {
        var go = new GameObject("Crumbs") { layer = 2 };
        go.transform.position = at;
        var body = go.AddComponent<CharacterController>();
        body.radius = 0.34f;
        body.height = 1.4f;
        body.center = new Vector3(0f, 0.72f, 0f);
        body.stepOffset = 0.25f;
        var crumbs = go.AddComponent<Crumbs>();
        crumbs.sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Sprites/crumbs.png");

        var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        sprite.transform.SetParent(go.transform, false);
        sprite.gameObject.AddComponent<Billboard>();
        crumbs.sprite = sprite;

        var blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(blob.GetComponent<Collider>());
        blob.name = "Shadow";
        blob.transform.SetParent(go.transform, false);
        blob.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        blob.transform.localScale = new Vector3(1.3f, 0.9f, 1f);
        var r = blob.GetComponent<MeshRenderer>();
        r.sharedMaterial = shadow;
        r.shadowCastingMode = ShadowCastingMode.Off;

        crumbs.bag = Put("TrashBag", go.transform, 0f, 0f, 0f, false, 1.6f);
        return crumbs;
    }

    static (Transform root, Transform view) Stage(string name, float x)
    {
        var root = new GameObject(name).transform;
        root.position = new Vector3(x, 0f, 0f);
        var view = new GameObject("View").transform;
        view.SetParent(root, false);
        view.localPosition = new Vector3(0f, 6.6f, -3.4f);
        view.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.1f, 0.15f) - view.localPosition);
        Lamp(root, new Vector3(-2.2f, 3.6f, 1.6f), Warm, 12f, 10f);
        Lamp(root, new Vector3(2.8f, 3f, -1.6f), Cyan, 6f, 9f);
        return (root, view);
    }

    static SinkStage BuildSink()
    {
        var (root, view) = Stage("Sink stage", 60f);
        Put("Basin", root, 0f, 0f);
        var stage = root.gameObject.AddComponent<SinkStage>();
        stage.view = view;
        stage.plate = Put("Plate", root, 0f, 0f);
        stage.sponge = Put("Sponge", root, 0.9f, -0.9f);
        stage.grimeSheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Sprites/grime.png");
        stage.grime = new SpriteRenderer[Shift.GrimePerPlate];
        for (int i = 0; i < stage.grime.Length; i++)
        {
            stage.grime[i] = new GameObject("Grime").AddComponent<SpriteRenderer>();
            stage.grime[i].transform.SetParent(stage.plate, false);
        }
        return stage;
    }

    static GriddleStage BuildGriddle()
    {
        var (root, view) = Stage("Griddle stage", 90f);
        Put("GriddleTop", root, 0f, 0f);
        var stage = root.gameObject.AddComponent<GriddleStage>();
        stage.view = view;
        stage.pancake = Put("Pancake", root, 0f, 0f);
        stage.spatula = Put("Spatula", root, 1.9f, -0.8f);
        return stage;
    }
}
