using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Builds the large Kampung map scene and places the reference house exactly once.
public static class KampungMapBuilder
{
    const string HouseFolder = "Assets/Environment/KampungHouse";
    const string HouseObj = HouseFolder + "/KampungHouse.obj";
    const string HouseMtl = HouseFolder + "/material.mtl";
    const string HouseMatFolder = HouseFolder + "/Materials";
    const string HousePrefab = HouseFolder + "/KampungHouse.prefab";
    const string WarungFolder = "Assets/Environment/WarungKelontong";
    const string WarungObj = WarungFolder + "/WarungKelontong.obj";
    const string WarungMtl = WarungFolder + "/material.mtl";
    const string WarungMatFolder = WarungFolder + "/Materials";
    const string WarungPrefab = WarungFolder + "/WarungKelontong.prefab";
    const float WarungX = -34f;
    const float WarungZ = 25f;
    const string HouseBFolder = "Assets/Environment/KampungHouseB";
    const string HouseBObj = HouseBFolder + "/KampungHouseB.obj";
    const string HouseBMtl = HouseBFolder + "/material.mtl";
    const string HouseBMatFolder = HouseBFolder + "/Materials";
    const string HouseBPrefab = HouseBFolder + "/KampungHouseB.prefab";
    const float HouseBX = -19.5f;
    const float HouseBZ = 0f;
    const float YardBFront = 9.9f;
    const float GateAL = -2.9f;
    const float GateAR = 0.9f;
    const float GateBL = HouseBX - 2.9f;
    const float GateBR = HouseBX + 0.9f;
    const string TreeFolder = "Assets/Environment/Trees";
    const string TreeOakPrefab = TreeFolder + "/Oak/Oak.prefab";
    const string TreeTallPrefab = TreeFolder + "/Tall/Tall.prefab";
    const string TreeBushPrefab = TreeFolder + "/Bush/Bush.prefab";
    const string GrassFolder = "Assets/Environment/Grass";
    const string GrassPrefab = GrassFolder + "/GrassClump.prefab";
    const string ShrubFolder = "Assets/Environment/Shrubs";
    const string ShrubRoundPrefab = ShrubFolder + "/ShrubRound/ShrubRound.prefab";
    const string ShrubWildPrefab = ShrubFolder + "/ShrubWild/ShrubWild.prefab";
    const string MapFolder = "Assets/Environment/KampungMap";
    const string MapMatFolder = MapFolder + "/Materials";
    const string TexFolder = MapFolder + "/Textures";
    const string ScenePath = "Assets/Scenes/KampungMap.unity";

    const float MapSize = 600f;
    const float MainRoadZ = 16f;
    const float CrossRoadX = 40f;
    const int TerrainRes = 150;

    static readonly System.Random Rng = new System.Random(20261110);
    static Mesh s_cube;
    static Mesh s_cylinder;
    static Material s_bark, s_wood, s_metal, s_dark, s_white, s_asphalt,
        s_dirt, s_concrete, s_water, s_grass;
    static Material[] s_leaf;
    static readonly Dictionary<int, Mesh> s_treeMeshes = new Dictionary<int, Mesh>();
    static GameObject s_treeOak, s_treeTall, s_treeBush;
    static GameObject s_grassClump, s_shrubRound, s_shrubWild;
    static List<Vector2> s_nearTrees = new List<Vector2>();

    [MenuItem("Tools/Kampung/Build Large Map (no quit)")]
    public static void BuildMapInEditor()
    {
        Run();
        Debug.Log("KAMPUNG_MAP_DONE");
    }

    [MenuItem("Tools/Kampung/Build Large Map")]
    public static void BuildAndCapture()
    {
        try
        {
            Run();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("KAMPUNG_MAP_FAILED " + e);
            EditorApplication.Exit(1);
        }
    }

    static void EnsureFolder(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }

    static void Run()
    {
        EnsureFolder(HouseMatFolder);
        EnsureFolder(WarungMatFolder);
        EnsureFolder(MapMatFolder);
        EnsureFolder(TexFolder);
        EnsureFolder("Assets/Scenes");
        AssetDatabase.Refresh();

        // ---------------------------------------------------------------- house
        var importer = AssetImporter.GetAtPath(HouseObj) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 32f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(HouseObj, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(HouseObj);
        if (model == null) throw new Exception("House OBJ did not import: " + HouseObj);

        var colors = ParseMtl(HouseMtl);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + HouseMtl);
        var houseMats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = HouseMatFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            m.SetColor("_BaseColor", c);
            float smoothness = kv.Key.Contains("Glass") ? 0.85f : (kv.Key.Contains("Metal") ? 0.55f : 0.18f);
            float metallic = kv.Key.Contains("Metal") ? 0.55f : 0f;
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            houseMats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "KampungHouse";
        AssignHouseMaterials(instance, houseMats);
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, HousePrefab);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save house prefab");
        Debug.Log("HOUSE_PREFAB " + HousePrefab);

        var warungPrefab = ImportWarungPrefab();
        Debug.Log("WARUNG_PREFAB " + WarungPrefab);

        var rukoPrefabs = new Dictionary<string, GameObject>();
        foreach (var spec in RukoSpecs)
        {
            rukoPrefabs[spec.Name] = ImportRukoPrefab(spec.Name);
            Debug.Log("RUKO_PREFAB " + spec.Name);
        }

        var townPrefabs = new Dictionary<string, GameObject>();
        foreach (var spec in TownSpecs)
        {
            townPrefabs[spec.Name] = ImportTownPrefab(spec.Name);
            Debug.Log("TOWN_PREFAB " + spec.Name);
        }

        var houseBPrefab = ImportHouseBPrefab();
        Debug.Log("HOUSE_B_PREFAB " + HouseBPrefab);

        s_treeOak = ImportTreePrefab("Oak", "Oak");
        s_treeTall = ImportTreePrefab("Tall", "Tall");
        s_treeBush = ImportTreePrefab("Bush", "Bush");
        Debug.Log("TREE_PREFABS oak=" + TreeOakPrefab + " tall=" + TreeTallPrefab + " bush=" + TreeBushPrefab);

        s_shrubRound = ImportShrubPrefab("ShrubRound", ShrubFolder + "/ShrubRound");
        s_shrubWild = ImportShrubPrefab("ShrubWild", ShrubFolder + "/ShrubWild");
        s_grassClump = ImportGrassPrefab();
        Debug.Log("GROUND_PREFABS round=" + ShrubRoundPrefab + " wild=" + ShrubWildPrefab
            + " grass=" + GrassPrefab);

        // ------------------------------------------------------------- new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildMaterials();
        BuildSkyAndLighting();
        BuildTerrain();
        BuildRoadNetwork();
        BuildHouseLot(prefab);
        BuildHouseBLot(houseBPrefab);
        BuildWarungLot(warungPrefab);
        BuildRukoTown(rukoPrefabs);
        BuildTown(townPrefabs);
        BuildPaddies();
        BuildFences();
        BuildPowerLine();
        BuildStreetLamps();
        BuildVegetation();
        BuildGroundCover();
        BuildPlayer();
        var cams = BuildCameras();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        var houses = new List<GameObject>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "KampungHouse") houses.Add(t.gameObject);
        Debug.Log("HOUSE_INSTANCES " + houses.Count + " at " +
                  (houses.Count > 0 ? houses[0].transform.position.ToString() : "none"));
        if (houses.Count != 1) throw new Exception("Expected exactly one house, found " + houses.Count);

        var housesB = new List<GameObject>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "KampungHouseB") housesB.Add(t.gameObject);
        Debug.Log("HOUSE_B_INSTANCES " + housesB.Count + " at " +
                  (housesB.Count > 0 ? housesB[0].transform.position.ToString() : "none"));
        if (housesB.Count != 1) throw new Exception("Expected exactly one house B, found " + housesB.Count);

        var warungs = new List<GameObject>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "WarungKelontong") warungs.Add(t.gameObject);
        Debug.Log("WARUNG_INSTANCES " + warungs.Count + " at " +
                  (warungs.Count > 0 ? warungs[0].transform.position.ToString() : "none"));
        if (warungs.Count != 1) throw new Exception("Expected exactly one warung, found " + warungs.Count);

        int rukoCount = 0;
        var rukoTownGo = GameObject.Find("RukoTown");
        if (rukoTownGo != null)
            foreach (var spec in RukoSpecs)
                if (rukoTownGo.transform.Find(spec.Name) != null) rukoCount++;
        Debug.Log("RUKO_INSTANCES " + rukoCount);
        if (rukoCount != RukoSpecs.Length)
            throw new Exception("Expected " + RukoSpecs.Length + " ruko, found " + rukoCount);

        int townCount = 0;
        var townRootGo = GameObject.Find("TownRow");
        if (townRootGo != null)
            foreach (var spec in TownSpecs)
                if (townRootGo.transform.Find(spec.Name) != null) townCount++;
        Debug.Log("TOWN_INSTANCES " + townCount);
        if (townCount != TownSpecs.Length)
            throw new Exception("Expected " + TownSpecs.Length + " town buildings, found " + townCount);

        string root = Directory.GetParent(Application.dataPath).FullName;
        bool skipCapture = false;
        foreach (var arg in Environment.GetCommandLineArgs())
            if (arg == "-kampungNoCapture") skipCapture = true;
        if (!skipCapture)
        {
            Capture(cams[0], Path.Combine(root, "KampungMap_Wide.png"));
            Capture(cams[1], Path.Combine(root, "KampungMap_Overview.png"));
            Capture(cams[2], Path.Combine(root, "KampungMap_House.png"));
            Capture(cams[3], Path.Combine(root, "KampungMap_Warung.png"));
            Capture(cams[4], Path.Combine(root, "KampungMap_HouseB.png"));
            Capture(cams[5], Path.Combine(root, "KampungMap_Duo.png"));
            Capture(cams[6], Path.Combine(root, "KampungMap_Forest.png"));
            Capture(cams[7], Path.Combine(root, "KampungMap_GateB.png"));
        }
        else
        {
            Debug.Log("CAPTURE_SKIPPED");
        }

        Debug.Log("KAMPUNG_MAP_OK scene=" + ScenePath);
    }

    // ------------------------------------------------------------------ mats
    static Dictionary<string, Color> ParseMtl(string path)
    {
        var result = new Dictionary<string, Color>();
        if (!File.Exists(path)) return result;
        string current = null;
        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (line.StartsWith("newmtl "))
            {
                current = line.Substring(7).Trim();
            }
            else if (line.StartsWith("Kd ") && current != null)
            {
                var p = line.Substring(3).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 3)
                {
                    result[current] = new Color(
                        float.Parse(p[0], CultureInfo.InvariantCulture),
                        float.Parse(p[1], CultureInfo.InvariantCulture),
                        float.Parse(p[2], CultureInfo.InvariantCulture));
                }
            }
        }
        return result;
    }

    static void AssignHouseMaterials(GameObject root, Dictionary<string, Material> mats, string label = "HOUSE")
    {
        int assigned = 0, missing = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var shared = r.sharedMaterials;
            for (int i = 0; i < shared.Length; i++)
            {
                string n = shared[i] != null ? shared[i].name : "";
                n = n.Replace(" (Instance)", "").Trim();
                Material target = null;
                if (n.Length > 0)
                {
                    if (mats.TryGetValue(n, out target)) { }
                    else
                    {
                        foreach (var kv in mats)
                        {
                            if (n == kv.Key || n.EndsWith(kv.Key) || n.Contains(kv.Key))
                            {
                                target = kv.Value;
                                break;
                            }
                        }
                    }
                }
                if (target != null) { shared[i] = target; assigned++; }
                else missing++;
            }
            r.sharedMaterials = shared;
        }
        Debug.Log(label + "_MATERIALS assigned=" + assigned + " missing=" + missing);
        if (missing > 0) throw new Exception(label + " materials missing: " + missing);
    }

    // ----------------------------------------------------------------- warung
    static GameObject ImportWarungPrefab()
    {
        EnsureFolder(WarungMatFolder);
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(WarungObj) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 32f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(WarungObj, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(WarungObj);
        if (model == null) throw new Exception("Warung OBJ did not import: " + WarungObj);

        var colors = ParseMtl(WarungMtl);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + WarungMtl);

        var mats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = WarungMatFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            m.SetColor("_BaseColor", c);

            bool glass = kv.Key.Contains("Glass");
            bool metal = kv.Key.Contains("Metal") || kv.Key.Contains("Zinc");
            m.SetFloat("_Smoothness", glass ? 0.88f : (metal ? 0.48f : 0.16f));
            m.SetFloat("_Metallic", kv.Key.Contains("Metal") ? 0.55f : (kv.Key.Contains("Zinc") ? 0.35f : 0f));

            // lit signage and the bare bulb so the shop reads at night
            bool lit = kv.Key.StartsWith("Sign") || kv.Key.StartsWith("Banner");
            if (lit)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * (kv.Key.StartsWith("Sign") ? 0.55f : 0.30f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (kv.Key == "LampWarm")
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1f, 0.90f, 0.72f) * 5.5f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            mats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "WarungKelontong";
        AssignHouseMaterials(instance, mats, "WARUNG");
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, WarungPrefab);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save warung prefab");
        return prefab;
    }

    // --------------------------------------------------------- house B import
    static GameObject ImportHouseBPrefab()
    {
        EnsureFolder(HouseBMatFolder);
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(HouseBObj) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 32f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(HouseBObj, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(HouseBObj);
        if (model == null) throw new Exception("House B OBJ did not import: " + HouseBObj);

        var colors = ParseMtl(HouseBMtl);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + HouseBMtl);

        var mats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = HouseBMatFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            m.SetColor("_BaseColor", c);

            bool glass = kv.Key.Contains("Curtain") ? false : kv.Key.Contains("Glass");
            bool metal = kv.Key.Contains("Metal");
            m.SetFloat("_Smoothness", glass ? 0.85f : (metal ? 0.55f : 0.18f));
            m.SetFloat("_Metallic", metal ? 0.55f : 0f);
            EditorUtility.SetDirty(m);
            mats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "KampungHouseB";
        AssignHouseMaterials(instance, mats, "HOUSE_B");
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, HouseBPrefab);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save house B prefab");
        return prefab;
    }

    // ---------------------------------------------------------- tree import
    static GameObject ImportTreePrefab(string name, string folder)
    {
        string dir = TreeFolder + "/" + folder;
        string obj = dir + "/" + name + ".obj";
        string mtl = dir + "/material.mtl";
        string matFolder = dir + "/Materials";
        string prefabPath = dir + "/" + name + ".prefab";
        EnsureFolder(matFolder);
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(obj) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 42f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(obj, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(obj);
        if (model == null) throw new Exception("Tree OBJ did not import: " + obj);

        var colors = ParseMtl(mtl);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + mtl);
        var mats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = matFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            m.SetColor("_BaseColor", c);
            bool bark = kv.Key.Contains("Bark");
            m.SetFloat("_Smoothness", bark ? 0.08f : 0.20f);
            m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            mats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "Tree" + name;
        AssignHouseMaterials(instance, mats, "TREE_" + name.ToUpperInvariant());
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save tree prefab " + name);
        return prefab;
    }

    // -------------------------------------------------------- shrub / grass import
    static GameObject ImportShrubPrefab(string name, string dir)
    {
        string obj = dir + "/" + name + ".obj";
        string mtl = dir + "/material.mtl";
        string matFolder = dir + "/Materials";
        string prefabPath = dir + "/" + name + ".prefab";
        EnsureFolder(matFolder);
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(obj) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 42f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(obj, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(obj);
        if (model == null) throw new Exception("Shrub OBJ did not import: " + obj);

        var colors = ParseMtl(mtl);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + mtl);
        var mats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = matFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.16f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Cull", 0f); // two-sided: leaves read from every angle
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            mats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = name;
        AssignHouseMaterials(instance, mats, "SHRUB_" + name.ToUpperInvariant());
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save shrub prefab " + name);
        return prefab;
    }

    static GameObject ImportGrassPrefab()
    {
        string obj = GrassFolder + "/Grass.obj";
        string texPath = GrassFolder + "/grass_diffuse.png";
        string matPath = GrassFolder + "/GrassBlades.mat";
        string prefabPath = GrassPrefab;
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(obj) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 60f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(obj, ImportAssetOptions.ForceUpdate);

        var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Trilinear;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.alphaIsTransparency = false;
            ti.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null) throw new Exception("Grass texture did not import: " + texPath);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = Shader.Find("Universal Render Pipeline/Lit");
        mat.SetColor("_BaseColor", new Color(0.86f, 1.0f, 0.82f, 1f));
        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Smoothness", 0.06f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Cull", 0f); // visible from both sides
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(obj);
        if (model == null) throw new Exception("Grass OBJ did not import: " + obj);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = "GrassClump";
        foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
        {
            var shared = r.sharedMaterials;
            for (int i = 0; i < shared.Length; i++) shared[i] = mat;
            r.sharedMaterials = shared;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        var dbgMesh = instance.GetComponentInChildren<MeshFilter>();
        var dbgRend = instance.GetComponentInChildren<MeshRenderer>();
        Debug.Log("GRASS_PREFAB uv=" + (dbgMesh != null ? dbgMesh.sharedMesh.uv.Length : -1)
            + " verts=" + (dbgMesh != null ? dbgMesh.sharedMesh.vertexCount : -1)
            + " mat=" + (dbgRend != null && dbgRend.sharedMaterial != null ? dbgRend.sharedMaterial.name : "null")
            + " tex=" + (dbgRend != null && dbgRend.sharedMaterial != null && dbgRend.sharedMaterial.GetTexture("_BaseMap") != null ? "yes" : "no")
            + " shader=" + (dbgRend != null && dbgRend.sharedMaterial != null ? dbgRend.sharedMaterial.shader.name : "null"));
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save grass prefab");
        return prefab;
    }

    // ------------------------------------------------------------- materials
    static Texture2D MakeTexture(string name, int size, Color a, Color b, float speckle, float seed)
    {
        string path = TexFolder + "/" + name + ".png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var rnd = new System.Random((int)(seed * 7919));
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise((x + seed * 31f) * 0.045f, (y + seed * 17f) * 0.045f);
                float n2 = Mathf.PerlinNoise((x + seed * 11f) * 0.22f, (y + seed * 7f) * 0.22f);
                Color c = Color.Lerp(a, b, Mathf.Clamp01(n * 0.8f + n2 * 0.3f));
                if (rnd.NextDouble() < speckle)
                    c *= (float)(0.82 + rnd.NextDouble() * 0.3);
                px[y * size + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MapMat(string name, Color color, Texture2D tex = null, float smooth = 0.15f, float metal = 0f)
    {
        string path = MapMatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        Color c = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        m.SetColor("_BaseColor", c);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BuildMaterials()
    {
        var grassTex = MakeTexture("grass", 512, new Color(0.33f, 0.44f, 0.21f),
            new Color(0.52f, 0.62f, 0.31f), 0.22f, 1.3f);
        var asphaltTex = MakeTexture("asphalt", 256, new Color(0.21f, 0.21f, 0.22f),
            new Color(0.34f, 0.34f, 0.34f), 0.35f, 4.7f);
        var dirtTex = MakeTexture("dirt", 256, new Color(0.36f, 0.29f, 0.21f),
            new Color(0.55f, 0.46f, 0.33f), 0.3f, 8.1f);

        s_grass = MapMat("Grass", Color.white, grassTex, 0.05f);
        s_asphalt = MapMat("Asphalt", Color.white, asphaltTex, 0.12f);
        s_dirt = MapMat("Dirt", Color.white, dirtTex, 0.05f);
        s_concrete = MapMat("ConcreteMap", new Color(0.66f, 0.64f, 0.59f), null, 0.12f);
        s_water = MapMat("PaddyWater", new Color(0.42f, 0.50f, 0.36f), null, 0.62f);
        s_white = MapMat("MarkingWhite", new Color(0.88f, 0.87f, 0.80f));
        s_dark = MapMat("WireBlack", new Color(0.05f, 0.05f, 0.05f));
        s_bark = MapMat("Bark", new Color(0.30f, 0.23f, 0.16f));
        s_wood = MapMat("FenceWood", new Color(0.44f, 0.32f, 0.20f));
        s_metal = MapMat("PoleMetal", new Color(0.46f, 0.46f, 0.47f), null, 0.45f, 0.3f);
        s_leaf = new[]
        {
            MapMat("LeafA", new Color(0.34f, 0.55f, 0.21f), null, 0.20f),
            MapMat("LeafB", new Color(0.43f, 0.64f, 0.27f), null, 0.20f),
            MapMat("LeafC", new Color(0.27f, 0.46f, 0.17f), null, 0.20f),
            MapMat("LeafD", new Color(0.50f, 0.68f, 0.30f), null, 0.20f),
            MapMat("LeafE", new Color(0.38f, 0.50f, 0.22f), null, 0.20f),
            MapMat("LeafPalm", new Color(0.36f, 0.56f, 0.22f), null, 0.20f),
        };
    }

    // ------------------------------------------------------------- sky/light
    static void BuildSkyAndLighting()
    {
        // ---- night mode -----------------------------------------------------
        string skyPath = MapMatFolder + "/Sky.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        sky.SetColor("_SkyTint", new Color(0.055f, 0.085f, 0.135f));
        sky.SetColor("_GroundColor", new Color(0.020f, 0.026f, 0.040f));
        sky.SetFloat("_AtmosphereThickness", 0.55f);
        sky.SetFloat("_SunSize", 0.015f);
        sky.SetFloat("_Exposure", 0.35f);
        RenderSettings.skybox = sky;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.060f, 0.078f, 0.118f);
        RenderSettings.ambientEquatorColor = new Color(0.034f, 0.038f, 0.052f);
        RenderSettings.ambientGroundColor = new Color(0.014f, 0.016f, 0.022f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.022f, 0.030f, 0.048f);
        RenderSettings.fogStartDistance = 240f;
        RenderSettings.fogEndDistance = 1300f;

        var moonGo = new GameObject("Moon");
        var moon = moonGo.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.62f, 0.72f, 0.95f);
        moon.intensity = 0.45f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.7f;
        moonGo.transform.rotation = Quaternion.Euler(34f, 212f, 0f);
        RenderSettings.sun = moon;

        // warm porch lights so the house reads at night
        for (int i = 0; i < 3; i++)
        {
            float x = new[] { -4.05f, 0.95f, 5.25f }[i];
            var go = new GameObject("PorchLight" + i);
            go.transform.position = new Vector3(x, 2.92f, 3.22f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.76f, 0.46f);
            l.intensity = 3.2f;
            l.range = 7f;
            l.shadows = LightShadows.None;
        }
    }

    // --------------------------------------------------------------- terrain
    static float H(float x, float z)
    {
        float d = Mathf.Sqrt(x * x + z * z);
        float village = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(72f, 155f, d));
        float hills = 20f * (Mathf.PerlinNoise(x * 0.006f + 3.1f, z * 0.006f + 7.7f) - 0.42f)
                    + 5f * (Mathf.PerlinNoise(x * 0.021f + 1f, z * 0.021f + 4f) - 0.5f);
        float ridge = 48f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(175f, 300f, d))
                    * (0.45f + 0.55f * Mathf.PerlinNoise(x * 0.0035f + 1.7f, z * 0.0035f + 9.2f));
        float h = (hills + ridge) * Mathf.Clamp01(village);

        // flatten the road corridors
        float corridor = Mathf.Max(
            Mathf.Clamp01((Mathf.Abs(z - MainRoadZ) - 5f) / 14f),
            Mathf.Clamp01((Mathf.Abs(x - CrossRoadX) - 5f) / 14f));
        h *= corridor;

        // flatten the paddy terrace area
        float paddy = Mathf.Clamp01((
            Mathf.Max(Mathf.Abs(x - 94f) - 45f, Mathf.Abs(z + 72f) - 38f)) / 16f);
        h *= paddy;
        return h;
    }

    static void BuildTerrain()
    {
        int n = TerrainRes;
        var verts = new Vector3[(n + 1) * (n + 1)];
        var uvs = new Vector2[verts.Length];
        var tris = new int[n * n * 6];
        for (int j = 0; j <= n; j++)
        {
            for (int i = 0; i <= n; i++)
            {
                float x = -MapSize * 0.5f + MapSize * i / n;
                float z = -MapSize * 0.5f + MapSize * j / n;
                int k = j * (n + 1) + i;
                verts[k] = new Vector3(x, H(x, z), z);
                uvs[k] = new Vector2(x * 0.06f, z * 0.06f);
            }
        }
        int t = 0;
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i;
                int b = a + 1;
                int c = a + (n + 1);
                int d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        }
        var mesh = new Mesh { name = "KampungTerrain" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject("Terrain");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = s_grass;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;

        // distant ridge walls are handled by the terrain height field
        var ridgeMat = MapMat("Ridge", new Color(0.24f, 0.34f, 0.19f));
        ridgeMat.SetFloat("_Smoothness", 0.02f);
    }

    // ---------------------------------------------------------------- meshes
    static Mesh FlatQuad(float x0, float z0, float x1, float z1, float y, float uvScale)
    {
        var mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(x0, y, z0), new Vector3(x0, y, z1),
            new Vector3(x1, y, z1), new Vector3(x1, y, z0),
        };
        mesh.uv = new[]
        {
            new Vector2(x0 * uvScale, z0 * uvScale), new Vector2(x0 * uvScale, z1 * uvScale),
            new Vector2(x1 * uvScale, z1 * uvScale), new Vector2(x1 * uvScale, z0 * uvScale),
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
        return mesh;
    }

    static GameObject Flat(string name, Transform parent, float x0, float z0, float x1, float z1,
        float y, Material mat, float uvScale = 0.125f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = FlatQuad(x0, z0, x1, z1, y, uvScale);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void BuildRoadNetwork()
    {
        var root = new GameObject("RoadNetwork").transform;

        // asphalt is split into short pieces so each piece receives the nearest street lamps
        for (float x = -250f; x < 250f; x += 20f)
        {
            float x1 = Mathf.Min(x + 20f, 250f);
            string key = Mathf.RoundToInt(x).ToString(CultureInfo.InvariantCulture);
            Flat("MainRoad_" + key, root, x, MainRoadZ - 4f, x1, MainRoadZ + 4f, 0.055f, s_asphalt);
            Flat("MainShoulderN_" + key, root, x, MainRoadZ + 4f, x1, MainRoadZ + 6.2f, 0.035f, s_dirt);
            Flat("MainShoulderS_" + key, root, x, MainRoadZ - 6.2f, x1, MainRoadZ - 4f, 0.035f, s_dirt);
        }
        for (float z = -250f; z < 250f; z += 20f)
        {
            float z1 = Mathf.Min(z + 20f, 250f);
            Flat("CrossRoad_" + Mathf.RoundToInt(z).ToString(CultureInfo.InvariantCulture), root,
                CrossRoadX - 3.5f, z, CrossRoadX + 3.5f, z1, 0.055f, s_asphalt);
        }
        Flat("Driveway", root, -2.7f, 9.5f, 0.7f, MainRoadZ - 4f, 0.065f, s_concrete);
        Flat("DrivewayB", root, GateBL + 0.15f, 9.5f, GateBR - 0.15f, MainRoadZ - 4f, 0.065f, s_concrete);
        Flat("VillageApron", root, -40f, MainRoadZ - 6.2f, -18f, MainRoadZ - 4.1f, 0.06f, s_concrete);
        Flat("VillageApron2", root, 18f, MainRoadZ - 6.2f, 40f, MainRoadZ - 4.1f, 0.06f, s_concrete);

        // dashed centre line on the main road
        var dashMat = s_white;
        var dashes = new List<CombineInstance>();
        for (float x = -248f; x < 248f; x += 9f)
        {
            if (Mathf.Abs(x - CrossRoadX) < 6f) continue;
            dashes.Add(new CombineInstance
            {
                mesh = FlatQuad(x, MainRoadZ - 0.09f, x + 4f, MainRoadZ + 0.09f, 0.07f, 1f),
                transform = Matrix4x4.identity,
            });
        }
        var dashMesh = new Mesh();
        dashMesh.CombineMeshes(dashes.ToArray(), true, false);
        dashMesh.RecalculateNormals();
        var dashGo = new GameObject("RoadDashes");
        dashGo.transform.SetParent(root, false);
        dashGo.AddComponent<MeshFilter>().sharedMesh = dashMesh;
        dashGo.AddComponent<MeshRenderer>().sharedMaterial = dashMat;

        // crossing road dashes
        var dashes2 = new List<CombineInstance>();
        for (float z = -248f; z < 248f; z += 9f)
        {
            if (z > MainRoadZ - 6f && z < MainRoadZ + 6f) continue;
            dashes2.Add(new CombineInstance
            {
                mesh = FlatQuad(CrossRoadX - 0.09f, z, CrossRoadX + 0.09f, z + 4f, 0.07f, 1f),
                transform = Matrix4x4.identity,
            });
        }
        var dash2 = new Mesh();
        dash2.CombineMeshes(dashes2.ToArray(), true, false);
        var dg2 = new GameObject("CrossRoadDashes");
        dg2.transform.SetParent(root, false);
        dg2.AddComponent<MeshFilter>().sharedMesh = dash2;
        dg2.AddComponent<MeshRenderer>().sharedMaterial = dashMat;

        // curbs near the village; the south curb leaves the driveway open
        Box("CurbN", root, new Vector3(0f, 0.12f, MainRoadZ + 4.3f), new Vector3(92f, 0.24f, 0.3f), s_concrete);
        Box("CurbSW", root, new Vector3(-24.9f, 0.12f, MainRoadZ - 4.3f), new Vector3(43.8f, 0.24f, 0.3f), s_concrete);
        Box("CurbSE", root, new Vector3(23.6f, 0.12f, MainRoadZ - 4.3f), new Vector3(45.2f, 0.24f, 0.3f), s_concrete);
        Box("CurbE", root, new Vector3(CrossRoadX + 3.8f, 0.12f, 0f), new Vector3(0.3f, 0.24f, 92f), s_concrete);
        Box("CurbW", root, new Vector3(CrossRoadX - 3.8f, 0.12f, 0f), new Vector3(0.3f, 0.24f, 92f), s_concrete);

        // road signs at the junction
        Sign(root, new Vector3(-20.5f, 0f, MainRoadZ - 5.8f), 0f);
        Sign(root, new Vector3(CrossRoadX - 8f, 0f, MainRoadZ + 7.2f), 90f);
    }

    // ----------------------------------------------------------- street lamps
    static Mesh s_sphere;

    static Mesh SphereMesh()
    {
        if (s_sphere == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s_sphere = go.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(go);
        }
        return s_sphere;
    }

    static Mesh TaperedMesh(float r0, float r1, float height, int sides)
    {
        var v = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            v.Add(new Vector3(Mathf.Cos(a) * r0, 0f, Mathf.Sin(a) * r0));
            v.Add(new Vector3(Mathf.Cos(a) * r1, height, Mathf.Sin(a) * r1));
        }
        for (int i = 0; i < sides; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(b); tris.Add(d); tris.Add(c);
        }
        int capA = v.Count;
        v.Add(Vector3.zero);
        int capB = v.Count;
        v.Add(new Vector3(0f, height, 0f));
        for (int i = 0; i < sides; i++)
        {
            int a = i * 2, c = a + 2;
            tris.Add(capA); tris.Add(a); tris.Add(c);
            tris.Add(capB); tris.Add(c + 1); tris.Add(a + 1);
        }
        var mesh = new Mesh();
        mesh.vertices = v.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }

    static Mesh TubeMesh(Vector3[] pts, float radius, int sides)
    {
        var v = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3 tangent = i == 0 ? pts[1] - pts[0]
                : i == pts.Length - 1 ? pts[i] - pts[i - 1]
                : pts[i + 1] - pts[i - 1];
            tangent.Normalize();
            Vector3 side = Vector3.Cross(tangent, Vector3.forward).normalized;
            Vector3 up = Vector3.Cross(side, tangent).normalized;
            // fall back for a straight vertical run
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                v.Add(pts[i] + (Mathf.Cos(a) * side + Mathf.Sin(a) * up) * radius);
            }
        }
        for (int i = 0; i < pts.Length - 1; i++)
        {
            for (int s = 0; s < sides; s++)
            {
                int a = i * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }
        var mesh = new Mesh();
        mesh.vertices = v.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t
            + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
            + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    static Vector3[] SampleCurve(Vector3[] ctrl, int stepsPerSpan)
    {
        var pts = new List<Vector3>();
        for (int i = 0; i < ctrl.Length - 1; i++)
        {
            Vector3 p0 = ctrl[Mathf.Max(i - 1, 0)];
            Vector3 p1 = ctrl[i];
            Vector3 p2 = ctrl[i + 1];
            Vector3 p3 = ctrl[Mathf.Min(i + 2, ctrl.Length - 1)];
            int steps = (i == ctrl.Length - 2) ? stepsPerSpan : stepsPerSpan - 1;
            for (int s = 0; s <= steps; s++)
                pts.Add(CatmullRom(p0, p1, p2, p3, s / (float)stepsPerSpan));
        }
        return pts.ToArray();
    }

    static Mesh GlowQuadMesh()
    {
        var mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
        return mesh;
    }

    const string LampGlowShader = @"
Shader ""Kampung/LampGlow""
{
    Properties
    {
        _Color (""Tint"", Color) = (0.66, 0.80, 0.95, 0.3)
    }
    SubShader
    {
        Tags { ""RenderType""=""Transparent"" ""Queue""=""Transparent"" ""RenderPipeline""=""UniversalPipeline"" }
        Pass
        {
            Name ""LampGlow""
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include ""Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl""
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }
            half4 Frag(Varyings IN) : SV_Target
            {
                float2 d = IN.uv * 2.0 - 1.0;
                float r = saturate(1.0 - dot(d, d));
                float falloff = r * r;
                return half4(_Color.rgb * _Color.a * falloff, 0.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
";

    static Material LampLensMaterial()
    {
        string path = MapMatFolder + "/LampLens.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", new Color(0.94f, 0.98f, 1f));
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.72f, 0.86f, 0.98f) * 3.4f);
        m.SetFloat("_Smoothness", 0.55f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    static Material LampGlowMaterial()
    {
        EnsureFolder(MapFolder + "/Shaders");
        string shaderPath = MapFolder + "/Shaders/LampGlow.shader";
        if (!File.Exists(shaderPath)) File.WriteAllText(shaderPath, LampGlowShader);
        AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceUpdate);
        var shader = Shader.Find("Kampung/LampGlow");
        if (shader == null)
        {
            AssetDatabase.Refresh();
            shader = Shader.Find("Kampung/LampGlow");
        }

        string path = MapMatFolder + "/LampGlow.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        if (shader != null) m.shader = shader;
        m.SetColor("_Color", new Color(0.60f, 0.76f, 0.95f, 0.24f));
        return m;
    }

    static GameObject LampPart(string name, Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void BuildStreetLamps()
    {
        var root = new GameObject("StreetLamps").transform;

        var metal = MapMat("LampMetal", new Color(0.215f, 0.235f, 0.265f), null, 0.35f, 0.65f);
        var lens = LampLensMaterial();
        var glow = LampGlowMaterial();

        var poleMesh = TaperedMesh(0.125f, 0.065f, 6.2f, 8);
        var collarMesh = TaperedMesh(0.065f, 0.055f, 0.12f, 12);
        var armMesh = TubeMesh(SampleCurve(new[]
        {
            new Vector3(0f, 6.15f, 0f), new Vector3(0.02f, 6.35f, 0f),
            new Vector3(0.15f, 6.85f, 0f), new Vector3(0.55f, 7.25f, 0f),
            new Vector3(1.10f, 7.35f, 0f), new Vector3(1.50f, 7.28f, 0f),
        }, 8), 0.038f, 10);
        var glowQuad = GlowQuadMesh();
        var bodyMesh = CubeMesh();
        var sphere = SphereMesh();
        var cylinder = CylinderMesh(10);

        var lampColor = new Color(0.88f, 0.95f, 1f);
        var lightMat = glow;

        for (float x = -187f; x <= 187f; x += 34f)
        {
            if (Mathf.Abs(x - CrossRoadX) < 18f) continue;

            float z = MainRoadZ - 5f;
            float y = Mathf.Max(H(x, z), 0f) + 0.04f;
            var lamp = new GameObject("PJU_" + Mathf.RoundToInt(x).ToString(CultureInfo.InvariantCulture));
            lamp.transform.SetParent(root, false);
            lamp.transform.position = new Vector3(x, y, z);
            lamp.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            LampPart("Baseplate", lamp.transform, bodyMesh, new Vector3(0f, 0.03f, 0f),
                new Vector3(0.55f, 0.05f, 0.55f), metal);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                var gusset = LampPart("Gusset" + i, lamp.transform, bodyMesh,
                    new Vector3(0f, 0.13f, 0f), new Vector3(0.16f, 0.18f, 0.03f), metal);
                gusset.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                gusset.transform.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.16f)
                    + new Vector3(0f, 0.13f, 0f);
            }
            for (int i = 0; i < 4; i++)
            {
                float sx = (i < 2) ? -0.20f : 0.20f;
                float sz = (i % 2 == 0) ? -0.20f : 0.20f;
                LampPart("Bolt" + i, lamp.transform, cylinder, new Vector3(sx, 0.075f, sz),
                    new Vector3(0.05f, 0.04f, 0.05f), s_metal);
            }

            LampPart("Pole", lamp.transform, poleMesh, Vector3.zero, Vector3.one, metal);
            LampPart("Collar", lamp.transform, collarMesh, new Vector3(0f, 6.14f, 0f), Vector3.one, metal);
            LampPart("Handhole", lamp.transform, bodyMesh, new Vector3(0f, 0.85f, 0.128f),
                new Vector3(0.11f, 0.36f, 0.02f), s_dark);

            LampPart("Arm", lamp.transform, armMesh, Vector3.zero, Vector3.one, metal);

            var head = new GameObject("Luminaire");
            head.transform.SetParent(lamp.transform, false);
            head.transform.localPosition = new Vector3(1.50f, 7.28f, 0f);
            head.transform.localRotation = Quaternion.Euler(0f, 0f, -7f);

            var spigot = LampPart("Spigot", head.transform, cylinder, new Vector3(0.06f, 0f, 0f),
                new Vector3(0.084f, 0.14f, 0.084f), metal);
            spigot.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            LampPart("Body", head.transform, bodyMesh, new Vector3(0.32f, 0f, 0f),
                new Vector3(0.52f, 0.075f, 0.24f), metal);
            LampPart("Nose", head.transform, sphere, new Vector3(0.57f, -0.005f, 0f),
                new Vector3(0.11f, 0.06f, 0.14f), metal);
            for (int f = 0; f < 8; f++)
                LampPart("Fin" + f, head.transform, bodyMesh,
                    new Vector3(0.26f, 0.045f, (f - 3.5f) * 0.022f),
                    new Vector3(0.24f, 0.028f, 0.008f), metal);
            LampPart("Lens", head.transform, bodyMesh, new Vector3(0.35f, -0.04f, 0f),
                new Vector3(0.26f, 0.012f, 0.15f), lens);
            LampPart("Photocell", head.transform, cylinder, new Vector3(0.18f, 0.058f, 0f),
                new Vector3(0.036f, 0.025f, 0.036f), s_dark);

            // real light under the head
            var lightGo = new GameObject("LampLight");
            lightGo.transform.SetParent(lamp.transform, false);
            lightGo.transform.localPosition = new Vector3(1.58f, 7.10f, 0f);
            lightGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = lampColor;
            spot.intensity = 130f;
            spot.range = 26f;
            spot.spotAngle = 72f;
            spot.innerSpotAngle = 34f;
            spot.shadows = LightShadows.None;

            var fillGo = new GameObject("LampFill");
            fillGo.transform.SetParent(lamp.transform, false);
            fillGo.transform.localPosition = new Vector3(1.56f, 7.08f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = lampColor;
            fill.intensity = 7f;
            fill.range = 6f;
            fill.shadows = LightShadows.None;

            // pool of light painted on the road
            var pool = new GameObject("LampPool");
            pool.transform.SetParent(lamp.transform, false);
            pool.transform.localPosition = new Vector3(2.55f, 0.075f - y, 0f);
            pool.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            pool.transform.localScale = new Vector3(15f, 15f, 1f);
            pool.AddComponent<MeshFilter>().sharedMesh = glowQuad;
            pool.AddComponent<MeshRenderer>().sharedMaterial = lightMat;
        }
    }

    static void Sign(Transform parent, Vector3 pos, float yaw)
    {
        var root = new GameObject("RoadSign");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box("Post", root.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.14f, 2.4f, 0.14f), s_metal);
        Box("Board", root.transform, new Vector3(0f, 2.2f, 0f), new Vector3(1.5f, 0.55f, 0.08f), s_white);
        Box("Stripe", root.transform, new Vector3(0f, 2.2f, 0.05f), new Vector3(1.2f, 0.10f, 0.02f), s_dark);
    }

    static void BuildHouseLot(GameObject prefab)
    {
        // the single house instance
        var house = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        house.name = "KampungHouse";
        house.transform.position = new Vector3(0f, 0.03f, 0f);
        house.transform.rotation = Quaternion.identity;

        var lot = new GameObject("HouseLot").transform;
        // lawn pads around the plot, ending at the front fence line
        Flat("LawnBack", lot, -16f, -14f, 16f, -4.2f, 0.02f, s_grass, 0.25f);
        Flat("LawnLeft", lot, -36.2f, -14f, -7.45f, 9.9f, 0.02f, s_grass, 0.25f);
        Flat("LawnRight", lot, 7.45f, -14f, 18f, 9.9f, 0.02f, s_grass, 0.25f);

        // house collision block
        var col = new GameObject("HouseCollider");
        col.transform.position = new Vector3(0f, 2.7f, -0.1f);
        var bc = col.AddComponent<BoxCollider>();
        bc.size = new Vector3(13.2f, 5.2f, 6.2f);

        // greenery comes from BuildVegetation so every tree uses the reference models

        // gate posts on the fence line, framing the driveway
        Box("GatePostL", lot, new Vector3(GateAL, 0.85f, YardBFront), new Vector3(0.45f, 1.7f, 0.45f), s_concrete);
        Box("GatePostR", lot, new Vector3(GateAR, 0.85f, YardBFront), new Vector3(0.45f, 1.7f, 0.45f), s_concrete);
        Box("GatePostCapL", lot, new Vector3(GateAL, 1.76f, YardBFront), new Vector3(0.58f, 0.12f, 0.58f), s_white);
        Box("GatePostCapR", lot, new Vector3(GateAR, 1.76f, YardBFront), new Vector3(0.58f, 0.12f, 0.58f), s_white);
    }

    // ----------------------------------------------------------- house B lot
    static void BuildHouseBLot(GameObject prefab)
    {
        var house = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        house.name = "KampungHouseB";
        house.transform.position = new Vector3(HouseBX, 0.03f, HouseBZ);
        house.transform.rotation = Quaternion.identity;

        var lot = new GameObject("HouseBLot").transform;

        // collision block mirrors the house footprint
        var col = new GameObject("HouseBCollider");
        col.transform.position = new Vector3(HouseBX, 2.7f, HouseBZ - 0.1f);
        var bc = col.AddComponent<BoxCollider>();
        bc.size = new Vector3(13.2f, 5.2f, 6.2f);

        // greenery comes from BuildVegetation so every tree uses the reference models

        // gate posts framing the second driveway
        Box("GatePostBL", lot, new Vector3(GateBL, 0.85f, YardBFront), new Vector3(0.45f, 1.7f, 0.45f), s_concrete);
        Box("GatePostBR", lot, new Vector3(GateBR, 0.85f, YardBFront), new Vector3(0.45f, 1.7f, 0.45f), s_concrete);
        Box("GatePostCapBL", lot, new Vector3(GateBL, 1.76f, YardBFront), new Vector3(0.58f, 0.12f, 0.58f), s_white);
        Box("GatePostCapBR", lot, new Vector3(GateBR, 1.76f, YardBFront), new Vector3(0.58f, 0.12f, 0.58f), s_white);

        // cool fluorescent porch tubes: the neighbour reads calmer than house A
        var tubeMat = MapMat("CoolPorchTube", new Color(0.88f, 0.95f, 1f), null, 0.45f);
        tubeMat.EnableKeyword("_EMISSION");
        tubeMat.SetColor("_EmissionColor", new Color(0.72f, 0.88f, 1f) * 3.4f);
        tubeMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(tubeMat);

        float[] doorX = { HouseBX - 4.05f, HouseBX + 0.95f, HouseBX + 5.25f };
        for (int i = 0; i < doorX.Length; i++)
        {
            Box("PorchTubeB" + i, lot, new Vector3(doorX[i], 2.94f, 3.20f),
                new Vector3(0.86f, 0.055f, 0.07f), tubeMat);

            var go = new GameObject("PorchLightB" + i);
            go.transform.position = new Vector3(doorX[i], 2.86f, 3.30f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.78f, 0.90f, 1f);
            l.intensity = 2.6f;
            l.range = 6.8f;
            l.shadows = LightShadows.None;
        }
    }

    // ------------------------------------------------------------- warung lot
    static void BuildWarungLot(GameObject prefab)
    {
        var warung = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        warung.name = "WarungKelontong";
        warung.transform.position = new Vector3(WarungX, 0.03f, WarungZ);
        warung.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        var lot = new GameObject("WarungLot").transform;

        // concrete apron linking the slab to the road shoulder
        Flat("WarungApron", lot, WarungX - 2.6f, 21.85f, WarungX + 2.6f, 22.75f, 0.05f, s_concrete);
        Flat("WarungSidePath", lot, WarungX - 4.2f, 22.6f, WarungX - 2.5f, 27.2f, 0.045f, s_dirt);

        // collision: slab, walls, posts and the goods out front
        SlabBox(lot, "WarungSlabCol", WarungX, 0.16f, WarungZ - 0.10f, 5.0f, 0.26f, 3.95f);
        SlabBox(lot, "WarungBackCol", WarungX, 1.29f, WarungZ + 1.50f, 4.10f, 2.52f, 0.28f);
        SlabBox(lot, "WarungRightCol", WarungX - 1.86f, 1.29f, WarungZ - 0.10f, 0.28f, 2.52f, 3.55f);
        SlabBox(lot, "WarungPostColA", WarungX + 1.92f, 1.23f, WarungZ - 1.78f, 0.20f, 2.40f, 0.20f);
        SlabBox(lot, "WarungPostColB", WarungX - 0.40f, 1.23f, WarungZ - 1.78f, 0.20f, 2.40f, 0.20f);
        SlabBox(lot, "WarungCabinetCol", WarungX + 0.62f, 0.84f, WarungZ - 1.02f, 1.76f, 1.10f, 0.62f);
        SlabBox(lot, "WarungLpgCol", WarungX - 1.16f, 0.58f, WarungZ - 1.05f, 0.85f, 0.55f, 0.90f);
        SlabBox(lot, "WarungBenchCol", WarungX + 0.72f, 0.59f, WarungZ - 1.53f, 1.10f, 0.55f, 0.35f);

        // warm shop lighting: hanging bulb, interior fill and a wash on the sign
        ShopLight("WarungBulb", new Vector3(WarungX - 0.62f, 2.10f, WarungZ - 1.02f),
                  new Color(1f, 0.79f, 0.50f), 6.4f, 11f);
        ShopLight("WarungInterior", new Vector3(WarungX, 2.24f, WarungZ + 0.55f),
                  new Color(1f, 0.84f, 0.62f), 4.2f, 7f);
        ShopLight("WarungSignWash", new Vector3(WarungX - 0.10f, 3.05f, WarungZ - 2.35f),
                  new Color(1f, 0.66f, 0.44f), 1.9f, 4.6f);
        ShopLight("WarungFacadeFill", new Vector3(WarungX + 2.4f, 3.4f, WarungZ - 4.6f),
                  new Color(0.72f, 0.82f, 1f), 2.8f, 12f);
    }
    // ------------------------------------------------------------------- ruko
    const string RukoRoot = "Assets/Environment/Ruko";

    struct RukoSpec
    {
        public string Name;
        public float X, Z, HalfX, HalfZ, Height;
    }

    static readonly RukoSpec[] RukoSpecs =
    {
        new RukoSpec { Name = "RukoWarteg",      X = -1.6f, Z = 26.5f, HalfX = 3.50f, HalfZ = 4.70f, Height = 7.73f },
        new RukoSpec { Name = "RukoBengkel",     X = 22.0f, Z = 26.5f, HalfX = 3.65f, HalfZ = 3.85f, Height = 5.71f },
        new RukoSpec { Name = "RukoBarokahCell", X = 29.5f, Z = 26.5f, HalfX = 3.40f, HalfZ = 3.95f, Height = 7.00f },
        // the minimarket and the laundry sit past the junction so the map keeps
        // an open view from the house gate; 1.25 m of air between the two walls
        new RukoSpec { Name = "RukoIndomaret",   X = 48.6f, Z = 26.5f, HalfX = 3.95f, HalfZ = 3.85f, Height = 4.93f },
        new RukoSpec { Name = "RukoLaundry",     X = 57.2f, Z = 26.5f, HalfX = 3.40f, HalfZ = 3.65f, Height = 5.11f },
    };

    static bool InRukoZone(float x, float z)
    {
        for (int i = 0; i < RukoSpecs.Length; i++)
        {
            var s = RukoSpecs[i];
            if (Mathf.Abs(x - s.X) < s.HalfX + 1.1f &&
                Mathf.Abs(z - s.Z) < s.HalfZ + 1.1f) return true;
        }
        return false;
    }

    static GameObject ImportRukoPrefab(string name)
    {
        string folder = RukoRoot + "/" + name;
        string objPath = folder + "/" + name + ".obj";
        string mtlPath = folder + "/material.mtl";
        string matFolder = folder + "/Materials";
        string prefabPath = folder + "/" + name + ".prefab";
        EnsureFolder(matFolder);
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(objPath) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 38f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(objPath, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
        if (model == null) throw new Exception("Ruko OBJ did not import: " + objPath);

        var colors = ParseMtl(mtlPath);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + mtlPath);

        var mats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = matFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;

            bool glass = kv.Key == "Glass";
            bool metal = kv.Key.Contains("Metal") || kv.Key.Contains("Chrome");
            m.SetFloat("_Smoothness", glass ? 0.92f : (metal ? 0.55f : 0.17f));
            m.SetFloat("_Metallic", metal ? 0.55f : 0f);

            if (glass)
            {
                // shopfront glass has to be see-through: the shelves and the
                // interior lamps should read from the street at night
                c.a = 0.30f;
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_AlphaClip", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            m.SetColor("_BaseColor", c);

            bool litSign = kv.Key.StartsWith("Sign") || kv.Key.StartsWith("Banner")
                || kv.Key.StartsWith("Op") || kv.Key.StartsWith("Indo");
            if (litSign)
            {
                m.EnableKeyword("_EMISSION");
                float strength = kv.Key.StartsWith("SignWhite") ? 0.30f : 0.50f;
                if (kv.Key.StartsWith("Indo")) strength = 0.24f;
                m.SetColor("_EmissionColor", c * strength);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (kv.Key.StartsWith("Lamp") || kv.Key == "AtmScreen")
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1f, 0.93f, 0.78f) * 4.2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            mats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = name;
        AssignHouseMaterials(instance, mats, "RUKO_" + name);
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save ruko prefab " + prefabPath);
        return prefab;
    }

    static void BuildRukoTown(Dictionary<string, GameObject> prefabs)
    {
        float apronRight = float.NegativeInfinity;
        var root = new GameObject("RukoTown").transform;

        foreach (var spec in RukoSpecs)
        {
            GameObject prefab;
            if (!prefabs.TryGetValue(spec.Name, out prefab))
                throw new Exception("Missing ruko prefab " + spec.Name);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = spec.Name;
            go.transform.SetParent(root, true);
            go.transform.position = new Vector3(spec.X, 0.03f, spec.Z);
            // the models are authored with the facade on +Z, the road sits on -Z
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            // concrete forecourt bridging the shopfront and the road shoulder.
            // neighbouring shops share one slab edge so the two aprons never
            // overlap and z-fight where the row is continuous
            float front = spec.Z - spec.HalfZ;
            float apronLeft = spec.X - spec.HalfX - 0.2f;
            if (apronLeft - apronRight < 0.6f) apronLeft = Mathf.Max(apronLeft, apronRight);
            float apronEnd = spec.X + spec.HalfX + 0.2f;
            if (apronEnd > apronLeft)
            {
                Flat(spec.Name + "Apron", root, apronLeft, 21.55f,
                     apronEnd, front + 0.15f, 0.055f, s_concrete);
                apronRight = apronEnd;
            }

            // collision shell: climbable slab plus the four walls
            var col = new GameObject(spec.Name + "Collision").transform;
            col.SetParent(root, false);
            SlabBox(col, "Slab", spec.X, 0.14f, spec.Z, spec.HalfX * 2f - 0.1f, 0.24f, spec.HalfZ * 2f - 0.1f);
            SlabBox(col, "WallFront", spec.X, 1.7f, spec.Z - spec.HalfZ + 0.16f, spec.HalfX * 2f, 3.4f, 0.30f);
            SlabBox(col, "WallBack", spec.X, 1.7f, spec.Z + spec.HalfZ - 0.16f, spec.HalfX * 2f, 3.4f, 0.30f);
            SlabBox(col, "WallLeft", spec.X - spec.HalfX + 0.16f, 1.7f, spec.Z, 0.30f, 3.4f, spec.HalfZ * 2f);
            SlabBox(col, "WallRight", spec.X + spec.HalfX - 0.16f, 1.7f, spec.Z, 0.30f, 3.4f, spec.HalfZ * 2f);

            // warm interior plus a wash over the lit sign board
            ShopLight(spec.Name + "Interior", new Vector3(spec.X, 2.30f, spec.Z - 0.4f),
                      new Color(1f, 0.87f, 0.70f), 3.2f, 8.5f);
            ShopLight(spec.Name + "SignWash", new Vector3(spec.X, 3.15f, spec.Z - spec.HalfZ - 1.1f),
                      new Color(1f, 0.80f, 0.55f), 1.5f, 5.4f);
        }

        Debug.Log("RUKO_PLACED " + RukoSpecs.Length);
    }

    // ------------------------------------------------------------------ town
    // twelve extra buildings from the second reference sheet: six shophouses in
    // two clusters, five houses across the road and the closed kontrakan on the
    // corner lot before the junction; every plot keeps several metres of ground
    const string TownRoot = "Assets/Environment/Town";

    struct TownSpec
    {
        public string Name;
        public float X, Z;
        public int Yaw;
        public float BoundX;          // half width of the whole plot incl. slab
        public float Front, Back;     // model reach past the walls
        public float WallX, WallZ;    // wall footprint for the collision shell
        public float Height;
        public bool Shop;
        public bool Closed;           // shutter down: no interior glow, sign wash only
    }

    static readonly TownSpec[] TownSpecs =
    {
        // north shoulder, east of the laundry: four shops facing the road
        new TownSpec { Name = "ShopBerkahCell",      X = 70f,   Z = 28.6f, Yaw = 180, BoundX = 5.15f, Front = 6.35f, Back = 3.85f, WallX = 3.70f, WallZ = 3.40f, Height = 3.90f, Shop = true },
        new TownSpec { Name = "ShopTokoMadura",      X = 83f,   Z = 28.6f, Yaw = 180, BoundX = 5.20f, Front = 6.50f, Back = 3.90f, WallX = 3.80f, WallZ = 3.50f, Height = 3.70f, Shop = true, Closed = true },
        new TownSpec { Name = "ShopWarungMadura",    X = 96f,   Z = 28.6f, Yaw = 180, BoundX = 5.10f, Front = 6.40f, Back = 3.90f, WallX = 3.80f, WallZ = 3.50f, Height = 3.70f, Shop = true, Closed = true },
        new TownSpec { Name = "ShopElektronik",      X = 110f,  Z = 28.6f, Yaw = 180, BoundX = 5.20f, Front = 6.40f, Back = 3.90f, WallX = 4.00f, WallZ = 3.50f, Height = 3.80f, Shop = true, Closed = true },
        // west of the warung, well past the trees that ring its yard
        new TownSpec { Name = "ShopBengkelMajuJaya", X = -58f,  Z = 28.6f, Yaw = 180, BoundX = 5.40f, Front = 6.70f, Back = 4.10f, WallX = 4.10f, WallZ = 3.70f, Height = 3.90f, Shop = true },
        new TownSpec { Name = "ShopDepotAir",        X = -72f,  Z = 28.6f, Yaw = 180, BoundX = 4.80f, Front = 6.10f, Back = 3.70f, WallX = 3.60f, WallZ = 3.30f, Height = 3.80f, Shop = true, Closed = true },
        // south shoulder: the closed kontrakan fills the empty corner lot
        // between the fenced compound and the junction, front to the road
        new TownSpec { Name = "KontrakanTutup",      X = 27f,   Z = 2.4f,  Yaw = 0,   BoundX = 5.60f, Front = 6.00f, Back = 3.90f, WallX = 4.60f, WallZ = 3.20f, Height = 3.90f, Shop = true, Closed = true },
        // south shoulder, east of the junction: five houses, front to the road
        new TownSpec { Name = "HouseTilesGrey",      X = 52f,   Z = 2.3f,  Yaw = 0,   BoundX = 5.55f, Front = 7.65f, Back = 4.65f, WallX = 4.20f, WallZ = 4.00f, Height = 3.40f, Shop = false },
        new TownSpec { Name = "HouseGreenCarport",   X = 64.5f, Z = 2.3f,  Yaw = 0,   BoundX = 6.35f, Front = 7.75f, Back = 4.75f, WallX = 4.30f, WallZ = 4.10f, Height = 3.50f, Shop = false },
        new TownSpec { Name = "HouseBlueModern",     X = 76.5f, Z = 2.3f,  Yaw = 0,   BoundX = 5.00f, Front = 6.95f, Back = 4.85f, WallX = 3.80f, WallZ = 4.20f, Height = 5.90f, Shop = false },
        new TownSpec { Name = "HouseOldYellow",      X = 88.5f, Z = 2.3f,  Yaw = 0,   BoundX = 5.95f, Front = 7.15f, Back = 4.15f, WallX = 3.60f, WallZ = 3.50f, Height = 3.00f, Shop = false },
        new TownSpec { Name = "HouseOrangeHedge",    X = 100.5f,Z = 2.3f,  Yaw = 0,   BoundX = 5.45f, Front = 7.65f, Back = 4.70f, WallX = 4.10f, WallZ = 4.00f, Height = 3.50f, Shop = false },
    };

    static bool InTownZone(float x, float z)
    {
        for (int i = 0; i < TownSpecs.Length; i++)
        {
            var s = TownSpecs[i];
            float zMin, zMax;
            if (s.Yaw == 180) { zMin = s.Z - s.Front; zMax = s.Z + s.Back; }
            else { zMin = s.Z - s.Back; zMax = s.Z + s.Front; }
            if (Mathf.Abs(x - s.X) < s.BoundX + 1.4f &&
                z > zMin - 1.4f && z < zMax + 1.4f) return true;
        }
        return false;
    }

    static GameObject ImportTownPrefab(string name)
    {
        string folder = TownRoot + "/" + name;
        string objPath = folder + "/" + name + ".obj";
        string mtlPath = folder + "/material.mtl";
        string matFolder = folder + "/Materials";
        string prefabPath = folder + "/" + name + ".prefab";
        EnsureFolder(matFolder);
        AssetDatabase.Refresh();

        var importer = AssetImporter.GetAtPath(objPath) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 38f;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(objPath, ImportAssetOptions.ForceUpdate);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
        if (model == null) throw new Exception("Town OBJ did not import: " + objPath);

        var colors = ParseMtl(mtlPath);
        if (colors.Count == 0) throw new Exception("No materials parsed from " + mtlPath);

        var mats = new Dictionary<string, Material>();
        foreach (var kv in colors)
        {
            string path = matFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            Color c = kv.Value;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;

            bool glass = kv.Key == "Glass";
            bool metal = kv.Key.Contains("Metal") || kv.Key.Contains("Chrome");
            m.SetFloat("_Smoothness", glass ? 0.90f : (metal ? 0.52f : 0.18f));
            m.SetFloat("_Metallic", metal ? 0.50f : 0f);

            if (glass)
            {
                c.a = 0.34f;
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_AlphaClip", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            m.SetColor("_BaseColor", c);

            bool litSign = kv.Key.StartsWith("Sign") || kv.Key.StartsWith("Banner")
                || kv.Key == "Board";
            if (litSign)
            {
                m.EnableKeyword("_EMISSION");
                float strength = kv.Key.StartsWith("SignWhite") ? 0.26f : 0.42f;
                m.SetColor("_EmissionColor", c * strength);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (kv.Key == "Lamp")
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1f, 0.93f, 0.78f) * 4.2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            mats[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = name;
        AssignHouseMaterials(instance, mats, "TOWN_" + name);
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        if (prefab == null) throw new Exception("Failed to save town prefab " + prefabPath);
        return prefab;
    }

    static void BuildTown(Dictionary<string, GameObject> prefabs)
    {
        var root = new GameObject("TownRow").transform;

        foreach (var spec in TownSpecs)
        {
            GameObject prefab;
            if (!prefabs.TryGetValue(spec.Name, out prefab))
                throw new Exception("Missing town prefab " + spec.Name);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = spec.Name;
            go.transform.SetParent(root, true);
            go.transform.position = new Vector3(spec.X, 0.03f, spec.Z);
            go.transform.rotation = Quaternion.Euler(0f, spec.Yaw, 0f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }

            // collision shell follows the building orientation, so the walls sit
            // on the model in both rows without re-deriving the world corners
            var col = new GameObject(spec.Name + "Collision").transform;
            col.SetParent(go.transform, false);
            LocalBox(col, "Slab", 0f, 0.14f, 0f, spec.WallX * 2f, 0.24f, spec.WallZ * 2f);
            LocalBox(col, "WallFront", 0f, spec.Height * 0.5f, spec.WallZ - 0.16f, spec.WallX * 2f, spec.Height, 0.30f);
            LocalBox(col, "WallBack", 0f, spec.Height * 0.5f, -spec.WallZ + 0.16f, spec.WallX * 2f, spec.Height, 0.30f);
            LocalBox(col, "WallLeft", -spec.WallX + 0.16f, spec.Height * 0.5f, 0f, 0.30f, spec.Height, spec.WallZ * 2f);
            LocalBox(col, "WallRight", spec.WallX - 0.16f, spec.Height * 0.5f, 0f, 0.30f, spec.Height, spec.WallZ * 2f);

            if (spec.Shop && spec.Closed)
            {
                // shutter down for the night: no light behind the steel door, just a
                // porch lamp left on so the shutter, padlock and TUTUP placard read
                // from the road
                ShopLight(spec.Name + "Porch",
                          go.transform.TransformPoint(new Vector3(0f, 2.35f, spec.WallZ + 0.95f)),
                          new Color(1f, 0.87f, 0.70f), 2.1f, 6.2f);
            }
            else if (spec.Shop)
            {
                ShopLight(spec.Name + "Interior",
                          go.transform.TransformPoint(new Vector3(0f, 2.25f, 1.10f)),
                          new Color(1f, 0.88f, 0.72f), 3.0f, 8f);
                ShopLight(spec.Name + "SignWash",
                          go.transform.TransformPoint(new Vector3(0f, Mathf.Min(3.0f, spec.Height - 0.7f), spec.WallZ + 1.4f)),
                          new Color(1f, 0.82f, 0.58f), 1.5f, 5.2f);
            }
            else
            {
                ShopLight(spec.Name + "Porch",
                          go.transform.TransformPoint(new Vector3(0f, 2.55f, spec.WallZ + 1.3f)),
                          new Color(1f, 0.88f, 0.70f), 1.1f, 4.6f);
            }

            Debug.Log("TOWN_BUILD " + spec.Name + " x=" + spec.X.ToString("F1")
                + " z=" + spec.Z.ToString("F1") + " yaw=" + spec.Yaw);
        }

        Debug.Log("TOWN_PLACED " + TownSpecs.Length);
    }

    static void LocalBox(Transform parent, string name, float x, float y, float z,
                         float sx, float sy, float sz)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        var bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(sx, sy, sz);
    }
    static void SlabBox(Transform parent, string name, float x, float y, float z,
                        float sx, float sy, float sz)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, z);
        var bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(sx, sy, sz);
    }

    static Light ShopLight(string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // ---------------------------------------------------------------- paddies
    static void BuildPaddies()
    {
        var root = new GameObject("RicePaddies").transform;
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                float x0 = 58f + i * 23f;
                float z0 = -104f + j * 20f;
                Flat("Paddy" + i + j, root, x0, z0, x0 + 20f, z0 + 17f, 0.07f, s_water, 0.1f);
                Box("Bund", root, new Vector3(x0 + 10f, 0.16f, z0 - 0.3f), new Vector3(20.6f, 0.3f, 0.6f), s_dirt);
                Box("Bund", root, new Vector3(x0 + 10f, 0.16f, z0 + 17.3f), new Vector3(20.6f, 0.3f, 0.6f), s_dirt);
                Box("Bund", root, new Vector3(x0 - 0.3f, 0.16f, z0 + 8.5f), new Vector3(0.6f, 0.3f, 17.6f), s_dirt);
                Box("Bund", root, new Vector3(x0 + 20.3f, 0.16f, z0 + 8.5f), new Vector3(0.6f, 0.3f, 17.6f), s_dirt);
            }
        }
        // small rice tufts
        for (int i = 0; i < 260; i++)
        {
            float x = 59f + (float)Rng.NextDouble() * 64f;
            float z = -103f + (float)Rng.NextDouble() * 57f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "RiceTuft";
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, 0.18f, z);
            go.transform.localScale = new Vector3(0.5f, 0.26f, 0.5f);
            go.GetComponent<MeshRenderer>().sharedMaterial = s_leaf[1];
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // ----------------------------------------------------------------- fences
    static void BuildFences()
    {
        var root = new GameObject("Fences").transform;
        // one shared compound; each gate opening ends exactly on its gate posts
        FenceRun(root, new Vector3(-36.2f, 0f, 9.9f), new Vector3(GateBL, 0f, 9.9f));
        FenceRun(root, new Vector3(GateBR, 0f, 9.9f), new Vector3(GateAL, 0f, 9.9f));
        FenceRun(root, new Vector3(GateAR, 0f, 9.9f), new Vector3(17f, 0f, 9.9f));
        // side boundaries
        FenceRun(root, new Vector3(-36.2f, 0f, 9.9f), new Vector3(-36.2f, 0f, -13f));
        FenceRun(root, new Vector3(17f, 0f, 9.9f), new Vector3(17f, 0f, -13f));
    }

    static void FenceRun(Transform parent, Vector3 a, Vector3 b)
    {
        float len = Vector3.Distance(a, b);
        int posts = Mathf.CeilToInt(len / 2.4f);
        for (int i = 0; i <= posts; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, (float)i / posts);
            var post = Box("FencePost", parent, p + new Vector3(0f, 0.6f, 0f), new Vector3(0.14f, 1.2f, 0.14f), s_wood);
            post.AddComponent<BoxCollider>();
        }
        Vector3 mid = (a + b) * 0.5f;
        Vector3 delta = b - a;
        float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        var rail1 = Box("FenceRail", parent, mid + new Vector3(0f, 0.95f, 0f), new Vector3(0.09f, 0.16f, len), s_wood);
        rail1.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        rail1.AddComponent<BoxCollider>();
        var rail2 = Box("FenceRail", parent, mid + new Vector3(0f, 0.55f, 0f), new Vector3(0.09f, 0.14f, len), s_wood);
        rail2.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        rail2.AddComponent<BoxCollider>();
    }

    // ------------------------------------------------------------- power line
    static void BuildPowerLine()
    {
        var root = new GameObject("PowerLine").transform;
        var tops = new List<Vector3>();
        for (float x = -200f; x <= 200f; x += 34f)
        {
            if (Mathf.Abs(x) < 24f) continue;
            if (InRukoZone(x, MainRoadZ + 6.4f)) continue;
            if (InTownZone(x, MainRoadZ + 6.4f)) continue;
            float z = MainRoadZ + 6.4f;
            float h = H(x, z);
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "UtilityPole";
            UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(root, false);
            pole.transform.position = new Vector3(x, h + 3.6f, z);
            pole.transform.localScale = new Vector3(0.24f, 3.6f, 0.24f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = s_metal;
            Box("Crossarm", root, new Vector3(x, h + 6.9f, z), new Vector3(1.7f, 0.12f, 0.14f), s_wood);
            tops.Add(new Vector3(x, h + 7.0f, z));
        }

        var lineMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        lineMat.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.06f));
        for (int i = 0; i < tops.Count - 1; i++)
        {
            for (int w = 0; w < 2; w++)
            {
                var go = new GameObject("Wire");
                go.transform.SetParent(root, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.material = lineMat;
                lr.useWorldSpace = true;
                lr.positionCount = 3;
                lr.startWidth = 0.055f;
                lr.endWidth = 0.055f;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                Vector3 a = tops[i] + new Vector3(0f, 0f, (w - 0.5f) * 0.7f);
                Vector3 b = tops[i + 1] + new Vector3(0f, 0f, (w - 0.5f) * 0.7f);
                lr.SetPosition(0, a);
                lr.SetPosition(1, (a + b) * 0.5f + Vector3.down * 0.75f);
                lr.SetPosition(2, b);
            }
        }
    }

    // ------------------------------------------------------------- vegetation
    static void BuildVegetation()
    {
        var root = new GameObject("Vegetation").transform;
        var near = new List<Vector2>();

        // 1) woodland belt behind the compound: the map should read as a forest
        //    clearing with a few buildings, not a lawn with dots of trees.
        //    Dense and slightly overlapping, so the wall of trunks reads as a
        //    thick, uneasy wood rather than a park.
        for (int i = 0; i < 320; i++)
        {
            float x = -100f + (float)Rng.NextDouble() * 158f;
            float z = -88f + (float)Rng.NextDouble() * 68f;
            TryDetailed(root, near, x, z, 0.9f, 0.5f, 3.2f);
        }

        // 2) dense stands around the village clearing
        for (int i = 0; i < 280; i++)
        {
            float ang = (float)Rng.NextDouble() * Mathf.PI * 2f;
            float rad = 42f + (float)Rng.NextDouble() * 72f;
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            TryDetailed(root, near, x, z, 0.85f, 0.55f, 3.4f);
        }

        // 2b) an extra inner thicket hugging the clearing, so the woods feel
        //     close and enclosing right where the player walks
        for (int i = 0; i < 280; i++)
        {
            float ang = (float)Rng.NextDouble() * Mathf.PI * 2f;
            float rad = 34f + (float)Rng.NextDouble() * 34f;
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            TryDetailed(root, near, x, z, 0.8f, 0.6f, 3.0f);
        }

        // 3) tree lines along both sides of the main road and the cross road.
        //    Two staggered rows per side make a dense, tunnel-like corridor.
        for (float x = -238f; x <= 238f; x += 8.6f)
        {
            if (Mathf.Abs(x - CrossRoadX) < 15f) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = MainRoadZ + side * (12.4f + (float)Rng.NextDouble() * 3.4f);
                TryDetailed(root, near, x + (float)(Rng.NextDouble() - 0.5) * 3f, z, 0.9f, 0.4f, 3.0f);
                if (Mathf.Abs(x) < 120f)
                {
                    float z2 = MainRoadZ + side * (18.5f + (float)Rng.NextDouble() * 5f);
                    TryDetailed(root, near, x + 3.6f + (float)(Rng.NextDouble() - 0.5) * 3f, z2, 0.95f, 0.5f, 3.4f);
                }
            }
        }
        for (float z = -238f; z <= 238f; z += 8.6f)
        {
            if (Mathf.Abs(z - MainRoadZ) < 15f) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = CrossRoadX + side * (12.4f + (float)Rng.NextDouble() * 3.4f);
                TryDetailed(root, near, x, z + (float)(Rng.NextDouble() - 0.5) * 3f, 0.9f, 0.4f, 3.0f);
                if (Mathf.Abs(z) < 120f)
                {
                    float x2 = CrossRoadX + side * (18.5f + (float)Rng.NextDouble() * 5f);
                    TryDetailed(root, near, x2, z + 3.6f + (float)(Rng.NextDouble() - 0.5) * 3f, 0.95f, 0.5f, 3.4f);
                }
            }
        }

        // 4) trees at the edge of the houses' own yards, kept clear of the walls
        PlaceTree(root, s_treeOak, -9.6f, -9.2f, 0.80f, true);
        PlaceTree(root, s_treeTall, 11.8f, -9.4f, 0.95f, true);
        PlaceTree(root, s_treeOak, -29.2f, -9.4f, 0.88f, true);
        PlaceTree(root, s_treeBush, -33.6f, 3.2f, 0.85f, true);
        PlaceTree(root, s_treeTall, 20.8f, 1.6f, 0.95f, true);
        PlaceTree(root, s_treeBush, 21.4f, -7.4f, 0.80f, true);
        PlaceTree(root, s_treeOak, -43.0f, 1.6f, 0.85f, true);
        //    a tighter back line so the yards feel hemmed in by the wood
        PlaceTree(root, s_treeTall, -14.0f, -13.2f, 1.00f, true);
        PlaceTree(root, s_treeOak, -24.4f, -13.6f, 0.92f, true);
        PlaceTree(root, s_treeBush, -36.4f, -12.4f, 0.90f, true);
        PlaceTree(root, s_treeTall, 1.6f, -13.8f, 0.95f, true);
        PlaceTree(root, s_treeOak, 16.2f, -12.6f, 0.88f, true);
        PlaceTree(root, s_treeBush, -2.2f, -14.4f, 0.85f, true);

        // 5) a little greenery around the warung, well away from its walls
        PlaceTree(root, s_treeOak, -43.4f, 24.0f, 0.95f, true);
        PlaceTree(root, s_treeBush, -25.4f, 30.0f, 0.85f, true);
        PlaceTree(root, s_treeTall, -41.6f, 32.0f, 0.90f, true);
        PlaceTree(root, s_treeTall, -47.6f, 31.5f, 0.95f, true);
        PlaceTree(root, s_treeBush, -24.6f, 23.8f, 0.90f, true);

        // 6) distant forest: low-poly stand-ins beyond the detailed ring
        int planted = 0;
        for (int i = 0; i < 5000 && planted < 2000; i++)
        {
            float x = -292f + (float)Rng.NextDouble() * 584f;
            float z = -292f + (float)Rng.NextDouble() * 584f;
            if (x * x + z * z < 112f * 112f) continue;
            if (!ValidTreeSpot(x, z)) continue;
            int kind = Rng.NextDouble() < 0.62 ? 0 : 1;
            float scale = 1.0f + (float)Rng.NextDouble() * 0.7f;
            Tree(root, new Vector3(x, H(x, z), z), scale, kind,
                (float)Rng.NextDouble() * 360f, false);
            planted++;
        }

        // 7) undergrowth
        for (int i = 0; i < 1300; i++)
        {
            float x = -292f + (float)Rng.NextDouble() * 584f;
            float z = -292f + (float)Rng.NextDouble() * 584f;
            if (!ValidTreeSpot(x, z)) continue;
            var bush = new GameObject("Bush");
            bush.transform.SetParent(root, false);
            bush.transform.position = new Vector3(x, H(x, z), z);
            bush.transform.rotation = Quaternion.Euler(0f, (float)Rng.NextDouble() * 360f, 0f);
            float s = 0.5f + (float)Rng.NextDouble() * 1.1f;
            bush.transform.localScale = new Vector3(s * 1.4f, s, s * 1.4f);
            bush.AddComponent<MeshFilter>().sharedMesh = BlobMesh(13, 1f, 1);
            var br = bush.AddComponent<MeshRenderer>();
            br.sharedMaterial = s_leaf[Rng.Next(5)];
            br.shadowCastingMode = ShadowCastingMode.Off;
        }

        // 8) stones along the road edge
        for (int i = 0; i < 40; i++)
        {
            float x = -120f + (float)Rng.NextDouble() * 240f;
            if (Mathf.Abs(x) < 16f) continue;
            if (InKontrakanClear(x, MainRoadZ - 5.5f)) continue;
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(rock.GetComponent<Collider>());
            rock.name = "Rock";
            rock.transform.SetParent(root, false);
            rock.transform.position = new Vector3(x, 0.15f, MainRoadZ - 6.5f + (float)Rng.NextDouble() * 2f);
            rock.transform.rotation = Quaternion.Euler((float)Rng.NextDouble() * 30f, (float)Rng.NextDouble() * 360f, 0f);
            rock.transform.localScale = new Vector3(0.4f + (float)Rng.NextDouble(), 0.3f, 0.5f);
            rock.GetComponent<MeshRenderer>().sharedMaterial = s_concrete;
        }

        Debug.Log("VEGETATION near=" + near.Count + " far=" + planted);
        s_nearTrees = near;
    }

    // ---------------------------------------------------------- ground cover
    static void BuildGroundCover()
    {
        var root = new GameObject("GroundCover").transform;
        int grass = 0, shrubs = 0;

        // 1) clusters of grass tufts in the open ground around the village
        for (int c = 0; c < 300 && grass < 760; c++)
        {
            float ang = (float)Rng.NextDouble() * Mathf.PI * 2f;
            float rad = 28f + (float)Rng.NextDouble() * 56f;
            float cx = Mathf.Cos(ang) * rad;
            float cz = Mathf.Sin(ang) * rad;
            if (!ValidGroundSpot(cx, cz)) continue;
            int n = 4 + Rng.Next(6);
            for (int k = 0; k < n && grass < 760; k++)
            {
                float x = cx + (float)(Rng.NextDouble() - 0.5) * 4.5f;
                float z = cz + (float)(Rng.NextDouble() - 0.5) * 4.5f;
                if (!ValidGroundSpot(x, z)) continue;
                PlaceGrass(root, x, z);
                grass++;
            }
        }

        // 2) grass along both shoulders of the main road, immediately past the dirt
        for (float x = -158f; x <= 158f && grass < 2560; x += 1.1f)
        {
            if (Mathf.Abs(x - CrossRoadX) < 8f) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 3; row++)
                {
                    float z = MainRoadZ + side * (5.9f + row * 1.75f + (float)Rng.NextDouble() * 1.0f);
                    float jx = x + row * 0.55f + (float)(Rng.NextDouble() - 0.5) * 1.2f;
                    if (InRukoZone(jx, z)) continue;
                    if (InTownZone(jx, z)) continue;
                    if (InKontrakanClear(jx, z)) continue;
                    PlaceGrass(root, jx, z);
                    grass++;
                }
            }
        }
        //    and along the cross road
        for (float z = -140f; z <= 140f && grass < 2850; z += 1.5f)
        {
            if (Mathf.Abs(z - MainRoadZ) < 9f) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = CrossRoadX + side * (5.8f + (float)Rng.NextDouble() * 2.0f);
                if (InKontrakanClear(x, z)) continue;
                PlaceGrass(root, x, z + (float)(Rng.NextDouble() - 0.5) * 1.4f);
                grass++;
            }
        }
        //    a ring around the warung forecourt
        for (int i = 0; i < 90; i++)
        {
            float ang = (float)Rng.NextDouble() * Mathf.PI * 2f;
            float rad = 4.2f + (float)Rng.NextDouble() * 4.0f;
            float x = WarungX + Mathf.Cos(ang) * rad;
            float z = WarungZ + Mathf.Sin(ang) * rad;
            if (!ValidGroundSpot(x, z)) continue;
            PlaceGrass(root, x, z);
            grass++;
        }

        // 3) shrubs tucked beside the trees so no trunk stands on bare ground
        for (int i = 0; i < s_nearTrees.Count; i++)
        {
            if (i % 3 != 0) continue;
            float baseX = s_nearTrees[i].x;
            float baseZ = s_nearTrees[i].y;
            int n = 1 + (i % 2);
            for (int k = 0; k < n; k++)
            {
                float ang = (float)Rng.NextDouble() * Mathf.PI * 2f;
                float rad = 1.1f + (float)Rng.NextDouble() * 1.5f;
                float x = baseX + Mathf.Cos(ang) * rad;
                float z = baseZ + Mathf.Sin(ang) * rad;
                if (!ValidGroundSpot(x, z)) continue;
                PlaceShrub(root, x, z);
                shrubs++;
            }
        }

        // 4) loose scrub across the open ground and roadside
        for (int i = 0; i < 140; i++)
        {
            float ang = (float)Rng.NextDouble() * Mathf.PI * 2f;
            float rad = 26f + (float)Rng.NextDouble() * 62f;
            float x = Mathf.Cos(ang) * rad;
            float z = Mathf.Sin(ang) * rad;
            if (!ValidGroundSpot(x, z)) continue;
            PlaceShrub(root, x, z);
            shrubs++;
        }

        var firstGrass = root.childCount > 0 ? root.GetChild(0).GetComponentInChildren<MeshRenderer>() : null;
        if (firstGrass != null && firstGrass.sharedMaterial != null)
            Debug.Log("GROUNDCOVER_FIRST mat=" + firstGrass.sharedMaterial.name
                + " tex=" + (firstGrass.sharedMaterial.GetTexture("_BaseMap") != null ? "yes" : "no")
                + " shader=" + firstGrass.sharedMaterial.shader.name);
        Debug.Log("GROUNDCOVER grass=" + grass + " shrubs=" + shrubs);
    }

    static bool InKontrakanClear(float x, float z)
    {
        // the closed kontrakan sits on the corner lot by the junction; its
        // forecourt and the verge between it and the road stay free of scrub
        return x > 19.5f && x < 36.0f && z > -2.0f && z < 13.8f;
    }

    static bool ValidGroundSpot(float x, float z)
    {
        // keep the fenced compound clean: the yard already has pots, trees and paving
        if (x > -40.2f && x < 21.0f && z > -16.6f && z < 12.6f) return false;
        // the kontrakan corner lot and the verge in front of it: scrub here used
        // to stand between the road and the new building and hid its facade
        if (InKontrakanClear(x, z)) return false;
        // asphalt plus a little margin, main road and cross road
        if (Mathf.Abs(z - MainRoadZ) < 5.4f && Mathf.Abs(x) < 262f) return false;
        if (Mathf.Abs(x - CrossRoadX) < 5.4f && Mathf.Abs(z) < 262f) return false;
        // rice paddies
        if (x > 48f && x < 142f && z > -118f && z < -28f) return false;
        // warung slab and its gutter
        if (x > -38.4f && x < -29.6f && z > 21.6f && z < 28.2f) return false;
        // keep the player's spawn clear of ground cover
        if (Mathf.Abs(x + 8f) < 4.5f && Mathf.Abs(z - 27f) < 4.5f) return false;
        // the five shophouses and their forecourts
        if (InRukoZone(x, z)) return false;
        // the extra town shops and houses
        if (InTownZone(x, z)) return false;
        return true;
    }

    static void PlaceGrass(Transform parent, float x, float z)
    {
        if (s_grassClump == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(s_grassClump);
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, H(x, z) + 0.01f, z);
        go.transform.rotation = Quaternion.Euler(0f, (float)Rng.NextDouble() * 360f, 0f);
        float s = 1.35f + (float)Rng.NextDouble() * 0.75f;
        go.transform.localScale = new Vector3(s, s * (0.9f + (float)Rng.NextDouble() * 0.4f), s);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void PlaceShrub(Transform parent, float x, float z)
    {
        var prefab = Rng.NextDouble() < 0.55 ? s_shrubRound : s_shrubWild;
        if (prefab == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, H(x, z), z);
        go.transform.rotation = Quaternion.Euler(0f, (float)Rng.NextDouble() * 360f, 0f);
        float s = 0.8f + (float)Rng.NextDouble() * 0.7f;
        go.transform.localScale = new Vector3(s, s * (0.9f + (float)Rng.NextDouble() * 0.35f), s);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static bool TryDetailed(Transform root, List<Vector2> placed, float x, float z,
        float minScale, float extraScale, float minDist = 4.3f)
    {
        if (x * x + z * z > 118f * 118f) return false;
        if (!ValidTreeSpot(x, z)) return false;
        if (TooClose(placed, x, z, minDist)) return false;

        int pick = Rng.Next(10);
        var prefab = pick < 5 ? s_treeOak : (pick < 8 ? s_treeTall : s_treeBush);
        float scale = minScale + (float)Rng.NextDouble() * extraScale;
        PlaceTree(root, prefab, x, z, scale, x * x + z * z < 42f * 42f);
        placed.Add(new Vector2(x, z));
        return true;
    }

    static bool TooClose(List<Vector2> placed, float x, float z, float minDist)
    {
        float sq = minDist * minDist;
        for (int i = 0; i < placed.Count; i++)
        {
            float dx = placed[i].x - x, dz = placed[i].y - z;
            if (dx * dx + dz * dz < sq) return true;
        }
        return false;
    }

    static void PlaceTree(Transform parent, GameObject prefab, float x, float z,
        float scale, bool castShadow)
    {
        if (prefab == null) return;
        // hard guard: nothing may stand on the asphalt, whichever path placed it
        if (Mathf.Abs(z - MainRoadZ) < 5.2f && Mathf.Abs(x) < 262f)
        {
            Debug.Log("TREE_REJECTED_ROAD x=" + x.ToString("F1") + " z=" + z.ToString("F1"));
            return;
        }
        if (Mathf.Abs(x - CrossRoadX) < 4.6f && Mathf.Abs(z) < 262f)
        {
            Debug.Log("TREE_REJECTED_CROSSROAD x=" + x.ToString("F1") + " z=" + z.ToString("F1"));
            return;
        }
        if (InRukoZone(x, z))
        {
            Debug.Log("TREE_REJECTED_RUKO x=" + x.ToString("F1") + " z=" + z.ToString("F1"));
            return;
        }
        if (InTownZone(x, z))
        {
            Debug.Log("TREE_REJECTED_TOWN x=" + x.ToString("F1") + " z=" + z.ToString("F1"));
            return;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, H(x, z), z);
        go.transform.rotation = Quaternion.Euler(0f, (float)Rng.NextDouble() * 360f, 0f);
        go.transform.localScale = Vector3.one * scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    static bool ValidTreeSpot(float x, float z)
    {
        // both houses and their yards: trees stay outside the fence, clear of walls
        if (x > -40.2f && x < 21.0f && z > -16.6f && z < 12.6f) return false;
        // road corridors, shoulders kept clear
        if (Mathf.Abs(z - MainRoadZ) < 11.5f && Mathf.Abs(x) < 262f) return false;
        if (Mathf.Abs(x - CrossRoadX) < 11.5f && Mathf.Abs(z) < 262f) return false;
        // rice paddies
        if (x > 48f && x < 142f && z > -118f && z < -28f) return false;
        // shophouse plots must stay clear of trunks
        if (InRukoZone(x, z)) return false;
        if (InTownZone(x, z)) return false;
        return true;
    }

    static Mesh BlobMesh(int seed, float radius, int subdiv = 0)
    {
        var rnd = new System.Random(seed);
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var v = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        var faces = new List<int>
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        for (int s = 0; s < subdiv; s++)
        {
            var mid = new Dictionary<long, int>();
            var next = new List<int>(faces.Count * 4);
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mid.TryGetValue(key, out int idx)) return idx;
                idx = v.Count;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                mid[key] = idx;
                return idx;
            }
            for (int i = 0; i < faces.Count; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            faces = next;
        }
        var jitter = new float[v.Count];
        for (int i = 0; i < v.Count; i++) jitter[i] = 0.84f + (float)rnd.NextDouble() * 0.30f;
        var mesh = new Mesh();
        var verts = new Vector3[v.Count];
        for (int i = 0; i < v.Count; i++) verts[i] = v[i].normalized * radius * jitter[i];
        mesh.vertices = verts;
        mesh.triangles = faces.ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }

    static Mesh CylinderMesh(int sides)
    {
        var v = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i <= sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 1f, Mathf.Sin(a) * 0.5f));
        }
        for (int i = 0; i < sides; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(b); tris.Add(d); tris.Add(c);
        }
        // caps
        int capA = v.Count;
        v.Add(new Vector3(0f, 0f, 0f));
        int capB = v.Count;
        v.Add(new Vector3(0f, 1f, 0f));
        for (int i = 0; i < sides; i++)
        {
            int a = i * 2, c = a + 2;
            tris.Add(capA); tris.Add(a); tris.Add(c);
            tris.Add(capB); tris.Add(c + 1); tris.Add(a + 1);
        }
        var mesh = new Mesh();
        mesh.vertices = v.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }

    static void AddPart(List<CombineInstance> list, Mesh mesh, Matrix4x4 m, int sub)
    {
        list.Add(new CombineInstance { mesh = mesh, transform = m, subMeshIndex = sub });
    }

    static Mesh BuildTreeMesh(int kind, float scale)
    {
        if (scale == 1f && s_treeMeshes.TryGetValue(kind, out var cached)) return cached;
        var trunkParts = new List<CombineInstance>();
        var leafParts = new List<CombineInstance>();
        var rnd = new System.Random(101 + kind * 17);
        float h = 4.2f + (float)rnd.NextDouble() * 2.2f;
        if (kind == 2) h = 6.8f + (float)rnd.NextDouble() * 2.0f;
        if (kind == 3) h = 6.2f + (float)rnd.NextDouble() * 1.8f;
        h *= scale;

        // trunk
        var trunkMat = Matrix4x4.TRS(new Vector3(0f, 0f, 0f), Quaternion.identity,
            new Vector3(0.34f * scale, h * 0.80f, 0.34f * scale));
        AddPart(trunkParts, CylinderMesh(7), trunkMat, 0);

        if (kind == 2)
        {
            // palm: leaning trunk + arcing fronds that droop below the crown
            var lean = Quaternion.Euler(5f, (float)rnd.NextDouble() * 360f, 4f);
            var palmTrunk = Matrix4x4.TRS(Vector3.zero, lean,
                new Vector3(0.17f * scale, h * 0.94f, 0.17f * scale));
            AddPart(trunkParts, CylinderMesh(8), palmTrunk, 0);
            Vector3 crown = lean * new Vector3(0f, h * 0.94f, 0f);
            int fronds = 11;
            for (int i = 0; i < fronds; i++)
            {
                float yaw = i * 360f / fronds + (float)rnd.NextDouble() * 12f;
                Vector3 pos = crown;
                for (int seg = 0; seg < 3; seg++)
                {
                    float pitch = 40f + seg * 17f;
                    float len = (1.05f - seg * 0.13f) * scale;
                    var rot = lean * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, pitch);
                    Vector3 dir = rot * Vector3.up;
                    AddPart(leafParts, CylinderMesh(4),
                        Matrix4x4.TRS(pos + dir * (len * 0.5f), rot,
                            new Vector3(0.8f * scale, len, 0.06f * scale)), 0);
                    pos += dir * len;
                }
            }
        }
        else
        {
            int blobs = kind == 0 ? 4 : (kind == 1 ? 5 : 3);
            for (int i = 0; i < blobs; i++)
            {
                float r = (0.95f + (float)rnd.NextDouble() * 0.6f) * scale;
                var pos = new Vector3(
                    ((float)rnd.NextDouble() - 0.5f) * 1.9f * scale,
                    h * 0.70f + (float)rnd.NextDouble() * h * 0.38f,
                    ((float)rnd.NextDouble() - 0.5f) * 1.9f * scale);
                AddPart(leafParts, BlobMesh(31 + kind * 9 + i, r, 1), Matrix4x4.Translate(pos), 0);
            }
        }

        var trunk = new Mesh { name = "Trunk" };
        trunk.CombineMeshes(trunkParts.ToArray(), true, true);
        trunk.RecalculateNormals();
        var leaves = new Mesh { name = "Leaves" };
        leaves.CombineMeshes(leafParts.ToArray(), true, true);
        leaves.RecalculateNormals();

        var mesh = new Mesh { name = "Tree" + kind };
        mesh.CombineMeshes(new[]
        {
            new CombineInstance { mesh = trunk, subMeshIndex = 0 },
            new CombineInstance { mesh = leaves, subMeshIndex = 0 },
        }, false, false);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (scale == 1f) s_treeMeshes[kind] = mesh;
        return mesh;
    }

    static void Tree(Transform parent, Vector3 pos, float scale, int kind,
        float yaw = -1f, bool castShadow = true)
    {
        if (yaw < 0f) yaw = (float)Rng.NextDouble() * 360f;
        var go = new GameObject("Tree");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<MeshFilter>().sharedMesh = BuildTreeMesh(kind, 1f);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { s_bark, s_leaf[kind == 2 ? 5 : Mathf.Abs(Mathf.FloorToInt(yaw / 23f)) % 5] };
        mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    static void Palm(Transform parent, Vector3 pos, float scale)
    {
        Tree(parent, pos, scale, 2);
    }

    // ----------------------------------------------------------------- player
    static void BuildPlayer()
    {
        var player = new GameObject("Player");
        player.transform.position = new Vector3(-8f, 0.12f, 27f);
        player.transform.rotation = Quaternion.Euler(0f, 184f, 0f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.slopeLimit = 50f;
        cc.stepOffset = 0.35f;

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 68f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 900f;
        camGo.tag = "MainCamera";
        camGo.AddComponent<AudioListener>();
        player.AddComponent<MapPlayerController>();
    }

    // ---------------------------------------------------------------- cameras
    static List<Camera> BuildCameras()
    {
        var wide = ShotCamera("WideShot", new Vector3(150f, 118f, 236f), new Vector3(-4f, 8f, -34f), 40f);
        var over = ShotCamera("OverviewShot", new Vector3(74f, 66f, 116f), new Vector3(2f, 2f, -6f), 42f);
        wide.clearFlags = CameraClearFlags.SolidColor;
        wide.backgroundColor = new Color(0.030f, 0.043f, 0.068f);
        over.clearFlags = CameraClearFlags.SolidColor;
        over.backgroundColor = new Color(0.030f, 0.043f, 0.068f);
        var house = ShotCamera("HouseShot", new Vector3(-21f, 9.5f, 27f), new Vector3(1.0f, 2.7f, 3.0f), 43f);
        var warung = ShotCamera("WarungShot", new Vector3(-39.6f, 3.4f, 18.4f),
                                new Vector3(WarungX, 1.95f, WarungZ - 0.4f), 46f);
        var houseB = ShotCamera("HouseBShot", new Vector3(-33.0f, 6.4f, 24.0f), new Vector3(-19.6f, 2.4f, 2.2f), 45f);
        var duo = ShotCamera("DuoShot", new Vector3(12.0f, 12.5f, 34.5f), new Vector3(-8.5f, 2.2f, 1.0f), 45f);
        var forest = ShotCamera("ForestShot", new Vector3(-64f, 22f, 40f), new Vector3(2f, 6f, 0f), 45f);
        var gate = ShotCamera("GateBShot", new Vector3(-19.5f, 8f, 28f), new Vector3(-19.5f, 1f, 4f), 42f);
        return new List<Camera> { wide, over, house, warung, houseB, duo, forest, gate };
    }

    static Camera ShotCamera(string name, Vector3 pos, Vector3 target, float fov)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.LookAt(target);
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1500f;
        cam.clearFlags = CameraClearFlags.Skybox;
        go.SetActive(false);
        return cam;
    }

    static void Capture(Camera cam, string path)
    {
        const int W = 1920, H = 1080;
        cam.gameObject.SetActive(true);
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();
        cam.Render(); // first render initialises GPU resident drawer; read the second
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        cam.gameObject.SetActive(false);
        Debug.Log("CAPTURE " + path + " size=" + W + "x" + H);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------ utils
    static Mesh CubeMesh()
    {
        if (s_cube == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s_cube = go.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(go);
        }
        return s_cube;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = CubeMesh();
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }
}

