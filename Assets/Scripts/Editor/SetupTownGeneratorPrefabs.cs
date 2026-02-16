using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// One-time setup script to configure TownGenerator with Medieval Kit prefabs.
/// Run via menu: Tools > The Pale > Setup Town Generator
/// </summary>
public static class SetupTownGeneratorPrefabs
{
    const string KIT_PATH = "Assets/Models/MedievalKit";
    
    [MenuItem("Tools/The Pale/Setup Town Generator Prefabs")]
    public static void Setup()
    {
        // Find or create TownGenerator
        TownGenerator generator = Object.FindObjectOfType<TownGenerator>();
        if (generator == null)
        {
            GameObject go = new GameObject("TownGenerator");
            generator = go.AddComponent<TownGenerator>();
            Debug.Log("[Setup] Created new TownGenerator GameObject");
        }
        
        Undo.RecordObject(generator, "Setup Town Generator Prefabs");
        
        // Load all models from Medieval Kit
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { KIT_PATH });
        
        // Categorize
        List<GameObject> walls = new List<GameObject>();
        List<GameObject> wallDoors = new List<GameObject>();
        List<GameObject> wallWindows = new List<GameObject>();
        List<GameObject> corners = new List<GameObject>();
        List<GameObject> floors = new List<GameObject>();
        List<GameObject> roofs = new List<GameObject>();
        List<GameObject> roofFronts = new List<GameObject>();
        List<GameObject> props = new List<GameObject>();
        List<GameObject> chimneys = new List<GameObject>();
        List<GameObject> balconies = new List<GameObject>();
        List<GameObject> fences = new List<GameObject>();
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            
            string name = prefab.name;
            
            // Walls with doors
            if (name.StartsWith("Wall_") && name.Contains("Door"))
            {
                wallDoors.Add(prefab);
            }
            // Walls with windows
            else if (name.StartsWith("Wall_") && name.Contains("Window"))
            {
                wallWindows.Add(prefab);
            }
            // Plain walls
            else if (name.StartsWith("Wall_") && name.Contains("Straight"))
            {
                walls.Add(prefab);
            }
            // Exterior corners
            else if (name.StartsWith("Corner_Exterior"))
            {
                corners.Add(prefab);
            }
            // Floors (not overhang corners)
            else if (name.StartsWith("Floor_") && !name.Contains("Overhang"))
            {
                floors.Add(prefab);
            }
            // Main roof pieces (sized ones)
            else if (name.StartsWith("Roof_RoundTiles_") || name.StartsWith("Roof_Wooden_2x1") && !name.Contains("Corner"))
            {
                roofs.Add(prefab);
            }
            // Roof fronts / gables
            else if (name.StartsWith("Roof_Front_"))
            {
                roofFronts.Add(prefab);
            }
            // Chimneys
            else if (name.StartsWith("Prop_Chimney"))
            {
                chimneys.Add(prefab);
            }
            // Balconies
            else if (name.StartsWith("Balcony_"))
            {
                balconies.Add(prefab);
            }
            // Fences
            else if (name.Contains("Fence"))
            {
                fences.Add(prefab);
            }
            // General props
            else if (name.StartsWith("Prop_") && !name.Contains("Fence") && !name.Contains("Chimney"))
            {
                props.Add(prefab);
            }
        }
        
        // Assign to generator
        generator.wallPrefabs = walls.ToArray();
        generator.wallDoorPrefabs = wallDoors.ToArray();
        generator.wallWindowPrefabs = wallWindows.ToArray();
        generator.cornerPrefabs = corners.ToArray();
        generator.floorPrefabs = floors.ToArray();
        generator.roofPrefabs = roofs.ToArray();
        generator.roofFrontPrefabs = roofFronts.ToArray();
        generator.propPrefabs = props.ToArray();
        generator.chimneyPrefabs = chimneys.ToArray();
        generator.balconyPrefabs = balconies.ToArray();
        generator.fencePrefabs = fences.ToArray();
        
        // Set sensible defaults
        generator.townRadius = 60f;
        generator.buildingSpacing = 15f;
        generator.density = 0.6f;
        generator.maxBuildings = 20;
        generator.minFloors = 1;
        generator.maxFloors = 2;
        generator.floorHeight = 3f;
        generator.wallLength = 4f;
        generator.largeHouseChance = 0.25f;
        generator.generateTownCenter = true;
        generator.generatePaths = false; // No path prefab yet
        generator.propDensity = 0.4f;
        
        EditorUtility.SetDirty(generator);
        
        Debug.Log($"[Setup Town Generator] Complete!\n" +
            $"  Walls: {walls.Count}\n" +
            $"  Door Walls: {wallDoors.Count}\n" +
            $"  Window Walls: {wallWindows.Count}\n" +
            $"  Corners: {corners.Count}\n" +
            $"  Floors: {floors.Count}\n" +
            $"  Roofs: {roofs.Count}\n" +
            $"  Roof Fronts: {roofFronts.Count}\n" +
            $"  Chimneys: {chimneys.Count}\n" +
            $"  Balconies: {balconies.Count}\n" +
            $"  Fences: {fences.Count}\n" +
            $"  Props: {props.Count}\n\n" +
            $"Now right-click the TownGenerator and select 'Generate Town'!");
        
        // Select the generator
        Selection.activeGameObject = generator.gameObject;
    }
}
