using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// Creates pre-built building prefabs from the Medieval Kit.
/// These work better than runtime assembly.
/// </summary>
public class BuildingPrefabCreator : EditorWindow
{
    private string kitPath = "Assets/Models/MedievalKit";
    private string outputPath = "Assets/Prefabs/Buildings";
    
    // Cached prefabs by category
    private GameObject[] walls;
    private GameObject[] wallsDoor;
    private GameObject[] wallsWindow;
    private GameObject[] corners;
    private GameObject[] floors;
    private GameObject[] roofs;
    private GameObject[] roofFronts;
    
    [MenuItem("Tools/Building Prefab Creator")]
    static void ShowWindow()
    {
        GetWindow<BuildingPrefabCreator>("Building Creator");
    }
    
    void OnGUI()
    {
        GUILayout.Label("Building Prefab Creator", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        kitPath = EditorGUILayout.TextField("Kit Path", kitPath);
        outputPath = EditorGUILayout.TextField("Output Path", outputPath);
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("Load Kit Pieces"))
        {
            LoadKitPieces();
        }
        
        GUILayout.Space(5);
        
        // Show counts
        if (walls != null)
        {
            EditorGUILayout.LabelField($"Walls: {walls.Length}, Doors: {wallsDoor.Length}, Windows: {wallsWindow.Length}");
            EditorGUILayout.LabelField($"Corners: {corners.Length}, Floors: {floors.Length}, Roofs: {roofs.Length}");
        }
        
        GUILayout.Space(10);
        GUILayout.Label("Create Building Prefabs", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Create Small Cottage (1x1, 1 floor)"))
        {
            CreateBuilding("Cottage_Small", 1, 1, 1);
        }
        
        if (GUILayout.Button("Create Medium House (2x1, 1 floor)"))
        {
            CreateBuilding("House_Medium", 2, 1, 1);
        }
        
        if (GUILayout.Button("Create Large House (2x2, 2 floors)"))
        {
            CreateBuilding("House_Large", 2, 2, 2);
        }
        
        if (GUILayout.Button("Create Tall House (1x1, 2 floors)"))
        {
            CreateBuilding("House_Tall", 1, 1, 2);
        }
        
        if (GUILayout.Button("Create Shop (2x1, 1 floor)"))
        {
            CreateBuilding("Shop", 2, 1, 1);
        }
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("Create ALL Preset Buildings"))
        {
            CreateBuilding("Cottage_Small", 1, 1, 1);
            CreateBuilding("Cottage_Medium", 1, 2, 1);
            CreateBuilding("House_Medium", 2, 1, 1);
            CreateBuilding("House_Large", 2, 2, 2);
            CreateBuilding("House_Tall", 1, 1, 2);
            CreateBuilding("House_TallWide", 2, 1, 2);
            CreateBuilding("Shop_Small", 1, 1, 1);
            CreateBuilding("Shop_Large", 2, 2, 1);
            Debug.Log("[BuildingPrefabCreator] Created all preset buildings!");
        }
        
        GUILayout.Space(10);
        EditorGUILayout.HelpBox(
            "1. Click 'Load Kit Pieces' first\n" +
            "2. Create building prefabs\n" +
            "3. Assign prefabs to SimpleTownGenerator",
            MessageType.Info
        );
    }
    
    void LoadKitPieces()
    {
        var allPrefabs = AssetDatabase.FindAssets("t:GameObject", new[] { kitPath })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(p => p != null)
            .ToArray();
        
        walls = allPrefabs.Where(p => 
            p.name.Contains("Wall_") && 
            p.name.Contains("Straight") && 
            !p.name.Contains("Door") && 
            !p.name.Contains("Window")).ToArray();
        
        wallsDoor = allPrefabs.Where(p => p.name.Contains("Wall_") && p.name.Contains("Door")).ToArray();
        wallsWindow = allPrefabs.Where(p => p.name.Contains("Wall_") && p.name.Contains("Window")).ToArray();
        corners = allPrefabs.Where(p => p.name.StartsWith("Corner_Exterior")).ToArray();
        floors = allPrefabs.Where(p => p.name.StartsWith("Floor_") && !p.name.Contains("Overhang")).ToArray();
        roofs = allPrefabs.Where(p => p.name.Contains("Roof_RoundTiles_")).ToArray();
        roofFronts = allPrefabs.Where(p => p.name.StartsWith("Roof_Front")).ToArray();
        
        Debug.Log($"[BuildingPrefabCreator] Loaded pieces from {kitPath}");
    }
    
    void CreateBuilding(string name, int widthUnits, int depthUnits, int floorCount)
    {
        if (walls == null || walls.Length == 0)
        {
            LoadKitPieces();
        }
        
        // Ensure output directory
        if (!Directory.Exists(outputPath))
        {
            Directory.CreateDirectory(outputPath);
            AssetDatabase.Refresh();
        }
        
        // Create building root
        GameObject building = new GameObject(name);
        
        // Constants (adjust based on actual kit dimensions)
        float wallUnit = 4f;    // Length of one wall segment
        float floorHeight = 3f; // Height of one floor
        
        float width = widthUnits * wallUnit;
        float depth = depthUnits * wallUnit;
        float halfW = width / 2f;
        float halfD = depth / 2f;
        
        System.Random rng = new System.Random(name.GetHashCode());
        
        for (int floor = 0; floor < floorCount; floor++)
        {
            float y = floor * floorHeight;
            bool isGround = floor == 0;
            
            // Front wall (Z-)
            for (int i = 0; i < widthUnits; i++)
            {
                float x = -halfW + wallUnit / 2f + i * wallUnit;
                
                GameObject wallPrefab;
                if (isGround && i == widthUnits / 2)
                    wallPrefab = GetRandom(wallsDoor, rng);
                else if (!isGround)
                    wallPrefab = GetRandom(wallsWindow, rng);
                else
                    wallPrefab = GetRandom(walls, rng);
                
                Place(wallPrefab, building.transform, new Vector3(x, y, -halfD), Quaternion.identity);
            }
            
            // Back wall (Z+)
            for (int i = 0; i < widthUnits; i++)
            {
                float x = -halfW + wallUnit / 2f + i * wallUnit;
                var wallPrefab = !isGround && rng.NextDouble() < 0.5 ? GetRandom(wallsWindow, rng) : GetRandom(walls, rng);
                Place(wallPrefab, building.transform, new Vector3(x, y, halfD), Quaternion.Euler(0, 180, 0));
            }
            
            // Left wall (X-)
            for (int i = 0; i < depthUnits; i++)
            {
                float z = -halfD + wallUnit / 2f + i * wallUnit;
                var wallPrefab = GetRandom(walls, rng);
                Place(wallPrefab, building.transform, new Vector3(-halfW, y, z), Quaternion.Euler(0, -90, 0));
            }
            
            // Right wall (X+)
            for (int i = 0; i < depthUnits; i++)
            {
                float z = -halfD + wallUnit / 2f + i * wallUnit;
                var wallPrefab = GetRandom(walls, rng);
                Place(wallPrefab, building.transform, new Vector3(halfW, y, z), Quaternion.Euler(0, 90, 0));
            }
            
            // Corners
            if (corners.Length > 0)
            {
                var corner = corners[rng.Next(corners.Length)];
                Place(corner, building.transform, new Vector3(-halfW, y, -halfD), Quaternion.identity);
                Place(corner, building.transform, new Vector3(halfW, y, -halfD), Quaternion.Euler(0, 90, 0));
                Place(corner, building.transform, new Vector3(halfW, y, halfD), Quaternion.Euler(0, 180, 0));
                Place(corner, building.transform, new Vector3(-halfW, y, halfD), Quaternion.Euler(0, 270, 0));
            }
        }
        
        // Roof
        if (roofs.Length > 0)
        {
            float roofY = floorCount * floorHeight;
            var roof = roofs[rng.Next(roofs.Length)];
            Place(roof, building.transform, new Vector3(0, roofY, 0), Quaternion.identity);
            
            // Roof fronts
            if (roofFronts.Length > 0)
            {
                var front = roofFronts[rng.Next(roofFronts.Length)];
                Place(front, building.transform, new Vector3(0, roofY, -halfD), Quaternion.identity);
                Place(front, building.transform, new Vector3(0, roofY, halfD), Quaternion.Euler(0, 180, 0));
            }
        }
        
        // Add static flags for batching
        SetStaticRecursive(building);
        
        // Save as prefab
        string prefabPath = $"{outputPath}/{name}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(building, prefabPath);
        
        // Cleanup scene object
        DestroyImmediate(building);
        
        Debug.Log($"[BuildingPrefabCreator] Created: {prefabPath}");
        
        // Select the new prefab
        Selection.activeObject = prefab;
    }
    
    GameObject GetRandom(GameObject[] array, System.Random rng)
    {
        if (array == null || array.Length == 0) return null;
        return array[rng.Next(array.Length)];
    }
    
    void Place(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot)
    {
        if (prefab == null) return;
        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetParent(parent);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = localRot;
    }
    
    void SetStaticRecursive(GameObject obj)
    {
        obj.isStatic = true;
        foreach (Transform child in obj.transform)
        {
            SetStaticRecursive(child.gameObject);
        }
    }
}
