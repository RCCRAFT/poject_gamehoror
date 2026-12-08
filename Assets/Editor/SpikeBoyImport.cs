using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class SpikeBoyImport
{
    const string Folder = "Assets/Characters/SpikeBoy";
    const string ObjPath = Folder + "/SpikeBoy.obj";
    const string MatFolder = Folder + "/Materials";
    const string PrefabPath = Folder + "/SpikeBoy.prefab";
    const string ScenePath = Folder + "/SpikeBoyPreview.unity";
    const string ShotPath = "SpikeBoyPreview.png";

    // baseColor, smoothness
    static readonly Dictionary<string, (Color color, float smooth)> Spec = new Dictionary<string, (Color, float)>
    {
        { "Skin",      (new Color(0.788f, 0.549f, 0.400f), 0.18f) },
        { "Hair",      (new Color(0.070f, 0.070f, 0.082f), 0.42f) },
        { "Shirt",     (new Color(0.088f, 0.084f, 0.082f), 0.08f) },
        { "Pants",     (new Color(0.140f, 0.140f, 0.150f), 0.10f) },
        { "ShoeUpper", (new Color(0.115f, 0.115f, 0.122f), 0.28f) },
        { "ShoeSole",  (new Color(0.870f, 0.855f, 0.820f), 0.14f) },
        { "Laces",     (new Color(0.800f, 0.785f, 0.750f), 0.08f) },
        { "EyeWhite",  (new Color(0.940f, 0.925f, 0.900f), 0.60f) },
        { "Iris",      (new Color(0.300f, 0.170f, 0.090f), 0.70f) },
        { "Pupil",     (new Color(0.030f, 0.024f, 0.020f), 0.80f) },
        { "Highlight", (new Color(1.000f, 1.000f, 1.000f), 0.90f) },
        { "Brow",      (new Color(0.060f, 0.055f, 0.058f), 0.20f) },
        { "Mouth",     (new Color(0.330f, 0.150f, 0.120f), 0.24f) },
    };

    [MenuItem("Tools/SpikeBoy/Import and Capture")]
    public static void BuildAndCapture()
    {
        try
        {
            Run();
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("SpikeBoy import failed: " + e);
            EditorApplication.Exit(1);
        }
    }

    static void Run()
    {
        AssetDatabase.Refresh();
        var importer = AssetImporter.GetAtPath(ObjPath) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 60f;
            importer.importTangents = ModelImporterTangents.None;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(ObjPath, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ObjPath);
        if (model == null) throw new System.Exception("model did not import: " + ObjPath);

        Directory.CreateDirectory(MatFolder);
        AssetDatabase.Refresh();

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.Exception("URP Lit shader not found");

        var materials = new Dictionary<string, Material>();
        foreach (var kv in Spec)
        {
            string path = MatFolder + "/" + kv.Key + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", kv.Value.color);
            mat.SetFloat("_Smoothness", kv.Value.smooth);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            materials[kv.Key] = mat;
        }
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "SpikeBoy";
        ApplyMaterials(instance, materials);

        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        Debug.Log("Saved prefab: " + PrefabPath);

        // ---- scene dressing -------------------------------------------------
        var camGo = new GameObject("PreviewCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 34f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.075f, 0.078f, 0.085f, 1f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 20f;
        camGo.transform.position = new Vector3(0.85f, 1.35f, 3.1f);
        camGo.transform.LookAt(new Vector3(0f, 0.92f, 0f));

        AddLight("Key", new Vector3(2.2f, 3.4f, 2.6f), new Color(1f, 0.96f, 0.90f), 1.05f, new Vector3(0.25f, -0.2f, -1f));
        AddLight("Fill", new Vector3(-2.6f, 1.9f, 1.9f), new Color(0.72f, 0.80f, 1f), 0.30f, new Vector3(-0.6f, -0.1f, -1f));
        AddLight("Rim", new Vector3(-0.6f, 2.6f, -2.8f), new Color(0.85f, 0.88f, 1f), 0.55f, new Vector3(-0.15f, -0.4f, 1f));

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, -0.002f, 0f);
        ground.transform.localScale = new Vector3(6f, 1f, 6f);
        var groundMat = new Material(shader);
        groundMat.SetColor("_BaseColor", new Color(0.10f, 0.105f, 0.12f));
        groundMat.SetFloat("_Smoothness", 0.25f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.24f, 0.27f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        // ---- render ---------------------------------------------------------
        const int W = 900, H = 1200;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };

        // URP needs one warm-up pass before light data is valid in batch mode.
        RenderPipeline.SubmitRenderRequest(cam, req);
        RenderPipeline.SubmitRenderRequest(cam, req);

        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        File.WriteAllBytes(ShotPath, tex.EncodeToPNG());
        RenderTexture.active = null;

        Debug.Log("SPIKEBOY_OK screenshot=" + Path.GetFullPath(ShotPath));
    }

    static void AddLight(string name, Vector3 pos, Color color, float intensity, Vector3 dir)
    {
        var go = new GameObject(name);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.Soft;
        light.shadowAngle = 30f;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(dir.normalized);
    }

    static void ApplyMaterials(GameObject instance, Dictionary<string, Material> materials)
    {
        var used = new HashSet<string>();
        var missing = new HashSet<string>();
        foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
        {
            var shared = r.sharedMaterials;
            for (int i = 0; i < shared.Length; i++)
            {
                string n = shared[i] != null ? shared[i].name.Replace("SpikeBoy_", "").Replace(" (Instance)", "").Trim() : "";
                Material target = null;
                if (n.Length > 0)
                {
                    foreach (var kv in materials)
                    {
                        if (n == kv.Key || n.EndsWith(kv.Key))
                        {
                            target = kv.Value;
                            break;
                        }
                    }
                }
                if (target == null) missing.Add(n.Length > 0 ? n : "<null>");
                else used.Add(target.name);
                shared[i] = target;
            }
            r.sharedMaterials = shared;
        }
        Debug.Log("Materials applied: " + string.Join(", ", used) + " | missing: " + string.Join(", ", missing));
    }
}
