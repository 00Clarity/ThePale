using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Sets up SimpleTownGenerator with Medieval Town Exteriors prefabs
/// Run via: Tools > The Pale > Setup Medieval Town Generator
/// </summary>
public static class SetupMedievalTownGenerator
{
    const string PREFAB_PATH = "Assets/MedievalTownExteriors/Prefabs";
    
    [MenuItem("Tools/The Pale/Setup Medieval Town Generator")]
    public static void Setup()
    {
        // Find or create SimpleTownGenerator
        SimpleTownGenerator generator = Object.FindObjectOfType<SimpleTownGenerator>();
        if (generator == null)
        {
            GameObject go = new GameObject("MedievalTownGenerator");
            generator = go.AddComponent<SimpleTownGenerator>();
            Debug.Log("[Setup] Created new SimpleTownGenerator GameObject");
        }
        
        Undo.RecordObject(generator, "Setup Medieval Town Generator");
        
        // Load prefabs
        List<GameObject> buildings = new List<GameObject>();
        List<GameObject> props = new List<GameObject>();
        List<GameObject> fences = new List<GameObject>();
        GameObject wellPrefab = null;
        GameObject lanternPrefab = null;
        
        // Buildings (a-f)
        for (char c = 'a'; c <= 'f'; c++)
        {
            GameObject building = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Building_{c}.prefab");
            if (building != null) buildings.Add(building);
        }
        
        // Well (town center)
        wellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Well.prefab");
        
        // Lantern post
        lanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Lantern_post.prefab");
        
        // Fences (a-c)
        for (char c = 'a'; c <= 'c'; c++)
        {
            GameObject fence = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/Fence_{c}.prefab");
            if (fence != null) fences.Add(fence);
        }
        
        // Props (decorative items)
        string[] propNames = new string[] {
            "Barrel", "Bucket", "Crate", 
            "Cart_a", "Cart_b",
            "Food_a", "Food_b",
            "Hay_a", "Hay_b", "Hay_c", "Hay_d",
            "Logs_a", "Logs_b",
            "Sack_a", "Sack_b",
            "Sign_a", "Sign_b", "Sign_c", "Sign_d",
            "Mushroom_a", "Mushroom_b", "Mushroom_c", "Mushroom_d",
            "Rock_a", "Rock_b", "Rock_c"
        };
        
        foreach (string propName in propNames)
        {
            GameObject prop = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_PATH}/{propName}.prefab");
            if (prop != null) props.Add(prop);
        }
        
        // Assign to generator
        generator.buildingPrefabs = buildings.ToArray();
        generator.townCenterPrefab = wellPrefab;
        generator.propPrefabs = props.ToArray();
        generator.fencePrefabs = fences.ToArray();
        generator.lanternPrefab = lanternPrefab;
        
        // Good defaults for this asset pack
        generator.townRadius = 80f;
        generator.buildingSpacing = 22f;
        generator.density = 0.5f;
        generator.maxBuildings = 12;
        generator.centerRadius = 10f;
        generator.propDensity = 0.5f;
        generator.propSpacing = 4f;
        generator.generateFences = true;
        generator.fenceChance = 0.25f;
        generator.lanternChance = 0.35f;
        generator.maxSlope = 30f;
        generator.terrainOffset = 0.05f;
        
        EditorUtility.SetDirty(generator);
        
        Debug.Log($"[Setup Medieval Town] Complete!\n" +
            $"  Buildings: {buildings.Count}\n" +
            $"  Props: {props.Count}\n" +
            $"  Fences: {fences.Count}\n" +
            $"  Town Center: {(wellPrefab != null ? "Well" : "None")}\n" +
            $"  Lantern: {(lanternPrefab != null ? "Yes" : "None")}\n\n" +
            $"Right-click SimpleTownGenerator > 'Generate Town' to create!");
        
        Selection.activeGameObject = generator.gameObject;
    }
}
