using UnityEngine;
using UnityEditor;
using System.IO;

public class SetupPolyHavenTerrain : EditorWindow
{
    [MenuItem("Tools/Setup PolyHaven Terrain Textures")]
    static void SetupTerrain()
    {
        string texturePath = "Assets/Textures/Terrain/PolyHaven";
        string layerPath = "Assets/Terrain/Layers/PolyHaven";
        
        // Create layer directory
        if (!Directory.Exists(layerPath))
            Directory.CreateDirectory(layerPath);
        
        // First, fix normal map import settings
        FixNormalMapImports(texturePath);
        
        // Define our terrain layers
        var layerDefs = new[] {
            new { name = "PH_Sand", diffuse = "sand_diff.jpg", normal = "sand_nor.jpg", tileSize = 15f },
            new { name = "PH_Grass", diffuse = "grass_rock_diff.jpg", normal = "grass_rock_nor.jpg", tileSize = 20f },
            new { name = "PH_Dirt", diffuse = "dirt_diff.jpg", normal = "dirt_nor.jpg", tileSize = 18f },
            new { name = "PH_Rock", diffuse = "rock_diff.jpg", normal = "rock_nor.jpg", tileSize = 12f },
        };
        
        TerrainLayer[] newLayers = new TerrainLayer[layerDefs.Length];
        
        for (int i = 0; i < layerDefs.Length; i++)
        {
            var def = layerDefs[i];
            string layerAssetPath = $"{layerPath}/{def.name}.terrainlayer";
            
            // Load or create terrain layer
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerAssetPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, layerAssetPath);
            }
            
            // Load textures
            string diffPath = $"{texturePath}/{def.diffuse}";
            string norPath = $"{texturePath}/{def.normal}";
            
            Texture2D diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            Texture2D norTex = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
            
            if (diffTex == null)
            {
                Debug.LogError($"Could not load diffuse: {diffPath}");
                continue;
            }
            
            layer.diffuseTexture = diffTex;
            layer.normalMapTexture = norTex;
            layer.tileSize = new Vector2(def.tileSize, def.tileSize);
            layer.tileOffset = Vector2.zero;
            layer.normalScale = 1f;
            layer.metallic = 0f;
            layer.smoothness = 0.1f; // Low smoothness for terrain
            
            EditorUtility.SetDirty(layer);
            newLayers[i] = layer;
            
            Debug.Log($"[PolyHaven] Created layer: {def.name}");
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        // Apply to terrain
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            terrain.terrainData.terrainLayers = newLayers;
            Debug.Log("[PolyHaven] Applied new terrain layers to active terrain");
            
            // Mark terrain dirty
            EditorUtility.SetDirty(terrain.terrainData);
            EditorUtility.SetDirty(terrain);
        }
        else
        {
            Debug.LogWarning("[PolyHaven] No active terrain found. Layers created but not applied.");
        }
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        
        Debug.Log("[PolyHaven] Terrain setup complete! You may need to repaint the terrain.");
    }
    
    static void FixNormalMapImports(string texturePath)
    {
        string[] normalMaps = { "sand_nor.jpg", "grass_rock_nor.jpg", "dirt_nor.jpg", "rock_nor.jpg" };
        
        foreach (string norMap in normalMaps)
        {
            string path = $"{texturePath}/{norMap}";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            
            if (importer != null)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
                Debug.Log($"[PolyHaven] Set {norMap} as normal map");
            }
        }
    }
    
    [MenuItem("Tools/Repaint Terrain with PolyHaven")]
    static void RepaintTerrain()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("No active terrain found!");
            return;
        }
        
        TerrainData td = terrain.terrainData;
        int width = td.alphamapWidth;
        int height = td.alphamapHeight;
        int layers = td.terrainLayers.Length;
        
        if (layers < 4)
        {
            Debug.LogError("Need at least 4 terrain layers. Run 'Setup PolyHaven Terrain Textures' first.");
            return;
        }
        
        float[,,] alphaMap = new float[width, height, layers];
        float[,] heights = td.GetHeights(0, 0, width, height);
        
        // Get terrain dimensions for slope calculation
        float terrainHeight = td.size.y;
        float heightmapScale = td.size.x / width;
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float h = heights[y, x]; // 0-1 normalized height
                float slope = CalculateSlope(heights, x, y, width, height, heightmapScale, terrainHeight);
                
                // Clear all layers
                for (int l = 0; l < layers; l++)
                    alphaMap[y, x, l] = 0f;
                
                // Layer 0: Sand (beaches, low areas)
                // Layer 1: Grass (lowland to midland)
                // Layer 2: Dirt (transition, paths)
                // Layer 3: Rock (steep slopes, high areas)
                
                if (h < 0.05f) // Beach level
                {
                    alphaMap[y, x, 0] = 1f; // Sand
                }
                else if (slope > 40f) // Very steep = rock
                {
                    alphaMap[y, x, 3] = 1f; // Rock
                }
                else if (slope > 25f) // Steep slope = dirt/rock blend
                {
                    float t = (slope - 25f) / 15f;
                    alphaMap[y, x, 2] = 1f - t; // Dirt
                    alphaMap[y, x, 3] = t;      // Rock
                }
                else if (h > 0.6f) // High altitude
                {
                    float t = Mathf.Clamp01((h - 0.6f) / 0.2f);
                    alphaMap[y, x, 3] = t;      // Rock at peaks
                    alphaMap[y, x, 2] = 1f - t; // Dirt below
                }
                else if (h < 0.15f) // Low areas - sand to grass transition
                {
                    float t = (h - 0.05f) / 0.1f;
                    alphaMap[y, x, 0] = 1f - t; // Sand
                    alphaMap[y, x, 1] = t;      // Grass
                }
                else // Midland - grass with some dirt
                {
                    // Add noise for variation
                    float noise = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                    if (noise > 0.6f)
                    {
                        alphaMap[y, x, 2] = 0.3f; // Some dirt patches
                        alphaMap[y, x, 1] = 0.7f; // Mostly grass
                    }
                    else
                    {
                        alphaMap[y, x, 1] = 1f; // Grass
                    }
                }
            }
        }
        
        td.SetAlphamaps(0, 0, alphaMap);
        
        EditorUtility.SetDirty(td);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        
        Debug.Log("[PolyHaven] Terrain repainted with height/slope-based texturing!");
    }
    
    static float CalculateSlope(float[,] heights, int x, int y, int width, int height, float scale, float terrainHeight)
    {
        // Sample neighboring heights
        float hL = x > 0 ? heights[y, x - 1] : heights[y, x];
        float hR = x < width - 1 ? heights[y, x + 1] : heights[y, x];
        float hD = y > 0 ? heights[y - 1, x] : heights[y, x];
        float hU = y < height - 1 ? heights[y + 1, x] : heights[y, x];
        
        // Calculate gradient
        float dX = (hR - hL) * terrainHeight / (2f * scale);
        float dY = (hU - hD) * terrainHeight / (2f * scale);
        
        // Slope in degrees
        float slope = Mathf.Atan(Mathf.Sqrt(dX * dX + dY * dY)) * Mathf.Rad2Deg;
        return slope;
    }
}
