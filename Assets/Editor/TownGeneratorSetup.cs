using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Editor helper to set up TownGenerator prefab references from the Medieval Kit.
/// </summary>
public class TownGeneratorSetup : EditorWindow
{
    private string kitPath = "Assets/Models/MedievalKit";
    private TownGenerator targetGenerator;
    
    [MenuItem("Tools/Town Generator Setup")]
    static void ShowWindow()
    {
        GetWindow<TownGeneratorSetup>("Town Generator Setup");
    }
    
    void OnGUI()
    {
        GUILayout.Label("Town Generator Setup", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        kitPath = EditorGUILayout.TextField("Kit Path", kitPath);
        targetGenerator = (TownGenerator)EditorGUILayout.ObjectField(
            "Target Generator", targetGenerator, typeof(TownGenerator), true);
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("Create Town Generator in Scene"))
        {
            CreateTownGenerator();
        }
        
        GUILayout.Space(5);
        
        EditorGUI.BeginDisabledGroup(targetGenerator == null);
        if (GUILayout.Button("Auto-Assign Prefabs"))
        {
            AssignPrefabs();
        }
        EditorGUI.EndDisabledGroup();
        
        GUILayout.Space(10);
        GUILayout.Label("Prefab Categories Found:", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Scan Kit"))
        {
            ScanKit();
        }
    }
    
    void CreateTownGenerator()
    {
        GameObject go = new GameObject("TownGenerator");
        targetGenerator = go.AddComponent<TownGenerator>();
        Selection.activeGameObject = go;
        
        AssignPrefabs();
        
        Debug.Log("[TownGeneratorSetup] Created TownGenerator and assigned prefabs");
    }
    
    void AssignPrefabs()
    {
        if (targetGenerator == null)
        {
            Debug.LogError("No TownGenerator selected!");
            return;
        }
        
        // Load all prefabs from kit
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { kitPath });
        List<GameObject> allPrefabs = new List<GameObject>();
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                allPrefabs.Add(prefab);
        }
        
        Debug.Log($"[TownGeneratorSetup] Found {allPrefabs.Count} prefabs in {kitPath}");
        
        // Categorize by name
        targetGenerator.wallPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Wall_") && 
                       !p.name.Contains("Door") && 
                       !p.name.Contains("Window") &&
                       p.name.Contains("Straight"))
            .ToArray();
        
        targetGenerator.wallDoorPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Wall_") && p.name.Contains("Door"))
            .ToArray();
        
        targetGenerator.wallWindowPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Wall_") && p.name.Contains("Window"))
            .ToArray();
        
        targetGenerator.cornerPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Corner_Exterior"))
            .ToArray();
        
        targetGenerator.floorPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Floor_") && !p.name.Contains("Half") && !p.name.Contains("Overhang"))
            .ToArray();
        
        targetGenerator.roofPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Roof_") && p.name.Contains("RoundTiles_"))
            .ToArray();
        
        targetGenerator.roofFrontPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Roof_Front"))
            .ToArray();
        
        targetGenerator.propPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Prop_") && !p.name.Contains("Chimney"))
            .ToArray();
        
        targetGenerator.chimneyPrefabs = allPrefabs
            .Where(p => p.name.Contains("Chimney"))
            .ToArray();
        
        targetGenerator.balconyPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Balcony"))
            .ToArray();
        
        EditorUtility.SetDirty(targetGenerator);
        
        Debug.Log($"[TownGeneratorSetup] Assigned prefabs:");
        Debug.Log($"  Walls: {targetGenerator.wallPrefabs.Length}");
        Debug.Log($"  Wall Doors: {targetGenerator.wallDoorPrefabs.Length}");
        Debug.Log($"  Wall Windows: {targetGenerator.wallWindowPrefabs.Length}");
        Debug.Log($"  Corners: {targetGenerator.cornerPrefabs.Length}");
        Debug.Log($"  Floors: {targetGenerator.floorPrefabs.Length}");
        Debug.Log($"  Roofs: {targetGenerator.roofPrefabs.Length}");
        Debug.Log($"  Roof Fronts: {targetGenerator.roofFrontPrefabs.Length}");
        Debug.Log($"  Props: {targetGenerator.propPrefabs.Length}");
        Debug.Log($"  Chimneys: {targetGenerator.chimneyPrefabs.Length}");
        Debug.Log($"  Balconies: {targetGenerator.balconyPrefabs.Length}");
    }
    
    void ScanKit()
    {
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { kitPath });
        
        Dictionary<string, int> categories = new Dictionary<string, int>();
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            
            // Get category (first part before underscore)
            string category = name.Split('_')[0];
            
            if (!categories.ContainsKey(category))
                categories[category] = 0;
            categories[category]++;
        }
        
        Debug.Log($"[TownGeneratorSetup] Kit scan results ({guids.Length} total):");
        foreach (var kvp in categories.OrderByDescending(x => x.Value))
        {
            Debug.Log($"  {kvp.Key}: {kvp.Value}");
        }
    }
    
    [MenuItem("Tools/Generate Town (Quick)")]
    static void QuickGenerate()
    {
        TownGenerator gen = FindObjectOfType<TownGenerator>();
        if (gen == null)
        {
            Debug.LogError("No TownGenerator in scene! Use Tools > Town Generator Setup first.");
            return;
        }
        
        gen.GenerateTown();
    }
    
    [MenuItem("Tools/Move Generator To View %#t")]  // Ctrl/Cmd + Shift + T
    static void MoveToView()
    {
        TownGenerator gen = FindObjectOfType<TownGenerator>();
        if (gen == null)
        {
            Debug.LogError("No TownGenerator in scene!");
            return;
        }
        
        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 camPos = SceneView.lastActiveSceneView.camera.transform.position;
            Vector3 camForward = SceneView.lastActiveSceneView.camera.transform.forward;
            
            Vector3 targetPos = camPos + camForward * 20f;
            targetPos.y = 0f;
            
            gen.transform.position = targetPos;
            Selection.activeGameObject = gen.gameObject;
            
            Debug.Log($"[TownGenerator] Moved to {targetPos}");
        }
    }
    
    [MenuItem("Tools/Generate Town Here %#g")]  // Ctrl/Cmd + Shift + G
    static void GenerateHere()
    {
        MoveToView();
        QuickGenerate();
    }
}
