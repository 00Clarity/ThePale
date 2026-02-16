using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TerrainGenerator))]
public class TerrainGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        TerrainGenerator generator = (TerrainGenerator)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        // Generate buttons
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.5f, 0.8f, 0.5f);
        if (GUILayout.Button("Generate", GUILayout.Height(30)))
        {
            generator.GenerateTerrain();
        }
        
        GUI.backgroundColor = new Color(0.6f, 0.6f, 0.9f);
        if (GUILayout.Button("Random Seed", GUILayout.Height(30)))
        {
            generator.RandomizeSeed();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Terrain Presets", EditorStyles.boldLabel);
        
        // Row 1: Basic terrain types
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Lowlands\n(Mostly Flat)"))
        {
            ApplyLowlandsPreset(generator);
        }
        
        if (GUILayout.Button("Highlands\n(Rolling Hills)"))
        {
            ApplyHighlandsPreset(generator);
        }
        
        if (GUILayout.Button("Mixed\n(Balanced)"))
        {
            ApplyMixedPreset(generator);
        }
        
        EditorGUILayout.EndHorizontal();
        
        // Row 2: THE PALE biomes
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("THE PALE Biomes", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Ashlands"))
        {
            ApplyAshlandsPreset(generator);
        }
        
        if (GUILayout.Button("Fungal Reaches"))
        {
            ApplyFungalPreset(generator);
        }
        
        if (GUILayout.Button("Pale Coast"))
        {
            ApplyCoastPreset(generator);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Crystalline Wastes"))
        {
            ApplyCrystallinePreset(generator);
        }
        
        if (GUILayout.Button("Underpale Entry"))
        {
            ApplyUnderpalePreset(generator);
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    void ApplyLowlandsPreset(TerrainGenerator g)
    {
        g.terrainHeight = 40f;
        g.baseScale = 300f;
        g.mountainousness = 0.1f;
        g.detailScale = 60f;
        g.detailStrength = 0.1f;
        g.generateValleys = true;
        g.valleyCount = 4;
        g.valleyWidth = 50f;
        g.flattenThreshold = 0.4f;
        g.flattenStrength = 0.8f;
        g.mountainThreshold = 0.85f;
        g.mountainSharpness = 2f;
        g.GenerateTerrain();
    }
    
    void ApplyHighlandsPreset(TerrainGenerator g)
    {
        g.terrainHeight = 80f;
        g.baseScale = 200f;
        g.mountainousness = 0.4f;
        g.detailScale = 40f;
        g.detailStrength = 0.15f;
        g.generateValleys = true;
        g.valleyCount = 2;
        g.valleyWidth = 40f;
        g.flattenThreshold = 0.2f;
        g.flattenStrength = 0.5f;
        g.mountainThreshold = 0.6f;
        g.mountainSharpness = 2f;
        g.GenerateTerrain();
    }
    
    void ApplyMixedPreset(TerrainGenerator g)
    {
        g.terrainHeight = 60f;
        g.baseScale = 250f;
        g.mountainousness = 0.25f;
        g.detailScale = 50f;
        g.detailStrength = 0.12f;
        g.generateValleys = true;
        g.valleyCount = 3;
        g.valleyWidth = 40f;
        g.flattenThreshold = 0.3f;
        g.flattenStrength = 0.6f;
        g.mountainThreshold = 0.7f;
        g.mountainSharpness = 2f;
        g.GenerateTerrain();
    }
    
    void ApplyAshlandsPreset(TerrainGenerator g)
    {
        // Volcanic plains with sudden rises, mostly flat with craters
        g.terrainHeight = 50f;
        g.baseScale = 300f;
        g.mountainousness = 0.35f;
        g.detailScale = 30f;
        g.detailStrength = 0.08f;
        g.generateValleys = true;
        g.valleyCount = 2;
        g.valleyWidth = 60f;
        g.flattenThreshold = 0.35f;
        g.flattenStrength = 0.85f;
        g.mountainThreshold = 0.75f;
        g.mountainSharpness = 3f; // Sharp volcanic peaks
        g.GenerateTerrain();
    }
    
    void ApplyFungalPreset(TerrainGenerator g)
    {
        // Bumpy, organic, mushroom-friendly terrain
        g.terrainHeight = 45f;
        g.baseScale = 150f;
        g.mountainousness = 0.2f;
        g.detailScale = 25f;
        g.detailStrength = 0.2f; // More bumpy detail
        g.generateValleys = true;
        g.valleyCount = 4;
        g.valleyWidth = 35f;
        g.flattenThreshold = 0.25f;
        g.flattenStrength = 0.5f;
        g.mountainThreshold = 0.8f;
        g.mountainSharpness = 1.5f; // Rounded hills
        g.GenerateTerrain();
    }
    
    void ApplyCoastPreset(TerrainGenerator g)
    {
        // Low, gentle slopes toward water
        g.terrainHeight = 30f;
        g.baseScale = 400f;
        g.mountainousness = 0.15f;
        g.detailScale = 80f;
        g.detailStrength = 0.1f;
        g.generateValleys = true;
        g.valleyCount = 5; // Many paths to coast
        g.valleyWidth = 45f;
        g.flattenThreshold = 0.5f;
        g.flattenStrength = 0.9f; // Very flat near water
        g.mountainThreshold = 0.9f;
        g.mountainSharpness = 2f;
        g.GenerateTerrain();
    }
    
    void ApplyCrystallinePreset(TerrainGenerator g)
    {
        // Jagged, fractured terrain
        g.terrainHeight = 70f;
        g.baseScale = 180f;
        g.mountainousness = 0.45f;
        g.detailScale = 20f;
        g.detailStrength = 0.25f; // Very detailed/fractured
        g.generateValleys = true;
        g.valleyCount = 2;
        g.valleyWidth = 25f;
        g.flattenThreshold = 0.15f;
        g.flattenStrength = 0.4f;
        g.mountainThreshold = 0.55f;
        g.mountainSharpness = 3.5f; // Sharp crystalline peaks
        g.GenerateTerrain();
    }
    
    void ApplyUnderpalePreset(TerrainGenerator g)
    {
        // Dramatic terrain with cave entry points (deep valleys)
        g.terrainHeight = 100f;
        g.baseScale = 200f;
        g.mountainousness = 0.5f;
        g.detailScale = 35f;
        g.detailStrength = 0.15f;
        g.generateValleys = true;
        g.valleyCount = 6; // Many deep valleys (cave entries)
        g.valleyWidth = 30f;
        g.flattenThreshold = 0.2f;
        g.flattenStrength = 0.3f;
        g.mountainThreshold = 0.5f;
        g.mountainSharpness = 2.5f;
        g.GenerateTerrain();
    }
}
