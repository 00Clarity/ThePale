using UnityEngine;

/// <summary>
/// Paints terrain based on height, slope, and biome regions.
/// Attach to same object as terrain.
/// </summary>
public class TerrainPainter : MonoBehaviour
{
    [Header("References")]
    public Terrain terrain;
    
    [Header("Terrain Layers (assign or auto-create)")]
    [Tooltip("Beach/sand - low elevation near water")]
    public TerrainLayer sandLayer;
    
    [Tooltip("Grass/lowlands - flat low areas")]
    public TerrainLayer grassLayer;
    
    [Tooltip("Dirt/dead grass - varied areas")]
    public TerrainLayer dirtLayer;
    
    [Tooltip("Rock - steep slopes and mountains")]
    public TerrainLayer rockLayer;
    
    [Tooltip("Snow/ash - high peaks")]
    public TerrainLayer peakLayer;
    
    [Header("Height Thresholds (0-1 of max height)")]
    public float beachHeight = 0.04f;
    public float lowlandHeight = 0.15f;
    public float midlandHeight = 0.35f;
    public float highlandHeight = 0.6f;
    
    [Header("Slope Thresholds (degrees)")]
    public float gentleSlope = 15f;
    public float steepSlope = 35f;
    
    [Header("Biome Variation")]
    public int seed = 42;
    public float biomeScale = 400f;
    [Range(0f, 1f)]
    public float biomeStrength = 0.3f;
    
    [Header("Colors (used if no textures assigned)")]
    public Color sandColor = new Color(0.76f, 0.70f, 0.50f);
    public Color grassColor = new Color(0.3f, 0.4f, 0.2f);
    public Color dirtColor = new Color(0.4f, 0.35f, 0.25f);
    public Color rockColor = new Color(0.35f, 0.35f, 0.38f);
    public Color peakColor = new Color(0.5f, 0.5f, 0.55f);
    
    [ContextMenu("Paint Terrain")]
    public void PaintTerrain()
    {
        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
            if (terrain == null)
            {
                Debug.LogError("[TerrainPainter] No terrain found!");
                return;
            }
        }
        
        // Ensure we have terrain layers
        EnsureTerrainLayers();
        
        TerrainData td = terrain.terrainData;
        int alphaRes = td.alphamapResolution;
        int heightRes = td.heightmapResolution;
        int layerCount = td.terrainLayers.Length;
        
        Debug.Log($"[TerrainPainter] Painting terrain: alphamap={alphaRes}x{alphaRes}, heightmap={heightRes}x{heightRes}, layers={layerCount}");
        
        // Create fresh alphamap covering every pixel
        float[,,] alphaMaps = new float[alphaRes, alphaRes, layerCount];
        float[,] heights = td.GetHeights(0, 0, heightRes, heightRes);
        
        int pixelsPainted = 0;
        
        System.Random rng = new System.Random(seed);
        Vector2 biomeOffset = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        
        for (int y = 0; y < alphaRes; y++)
        {
            for (int x = 0; x < alphaRes; x++)
            {
                // Sample height (alphamap and heightmap may have different resolutions)
                float hx = x / (float)(alphaRes - 1) * (heightRes - 1);
                float hy = y / (float)(alphaRes - 1) * (heightRes - 1);
                
                int hxi = Mathf.Clamp((int)hx, 0, heightRes - 2);
                int hyi = Mathf.Clamp((int)hy, 0, heightRes - 2);
                
                float height = heights[hyi, hxi];
                
                // Calculate slope
                float slope = CalculateSlope(heights, hxi, hyi, heightRes, td);
                
                // Biome noise
                float nx = x / (float)(alphaRes - 1);
                float ny = y / (float)(alphaRes - 1);
                float biomeNoise = Mathf.PerlinNoise(
                    (nx * 3200 + biomeOffset.x) / biomeScale,
                    (ny * 3200 + biomeOffset.y) / biomeScale
                );
                
                // Determine weights
                float[] weights = new float[5];
                
                // Water/beach
                if (height < beachHeight)
                {
                    weights[0] = 1f; // Sand
                }
                // Lowlands
                else if (height < lowlandHeight)
                {
                    if (slope > steepSlope)
                    {
                        weights[3] = 1f; // Rock on steep slopes
                    }
                    else
                    {
                        // Blend grass and dirt based on biome
                        float t = Mathf.Lerp(0.5f, biomeNoise, biomeStrength);
                        weights[1] = t;       // Grass
                        weights[2] = 1f - t;  // Dirt
                    }
                }
                // Midlands
                else if (height < midlandHeight)
                {
                    if (slope > steepSlope)
                    {
                        weights[3] = 1f; // Rock
                    }
                    else if (slope > gentleSlope)
                    {
                        // Mix dirt and rock
                        float t = (slope - gentleSlope) / (steepSlope - gentleSlope);
                        weights[2] = 1f - t; // Dirt
                        weights[3] = t;      // Rock
                    }
                    else
                    {
                        // Mostly dirt with some grass
                        float t = Mathf.Lerp(0.3f, biomeNoise * 0.5f, biomeStrength);
                        weights[1] = t;       // Grass
                        weights[2] = 1f - t;  // Dirt
                    }
                }
                // Highlands
                else if (height < highlandHeight)
                {
                    if (slope > gentleSlope)
                    {
                        weights[3] = 1f; // Rock
                    }
                    else
                    {
                        // Rock and dirt mix
                        weights[2] = 0.3f; // Dirt
                        weights[3] = 0.7f; // Rock
                    }
                }
                // Peaks
                else
                {
                    if (slope > steepSlope)
                    {
                        weights[3] = 1f; // Bare rock
                    }
                    else
                    {
                        // Peak material (snow/ash)
                        float t = (height - highlandHeight) / (1f - highlandHeight);
                        weights[3] = 1f - t; // Rock
                        weights[4] = t;      // Peak
                    }
                }
                
                // Normalize weights - ensure every pixel has valid values
                float total = 0;
                for (int i = 0; i < 5; i++) total += weights[i];
                
                if (total > 0.001f)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        alphaMaps[y, x, i] = weights[i] / total;
                    }
                }
                else
                {
                    // Fallback: paint based on height alone
                    if (height < beachHeight)
                        alphaMaps[y, x, 0] = 1f; // Sand
                    else if (height < lowlandHeight)
                        alphaMaps[y, x, 1] = 1f; // Grass
                    else if (height < midlandHeight)
                        alphaMaps[y, x, 2] = 1f; // Dirt
                    else if (height < highlandHeight)
                        alphaMaps[y, x, 3] = 1f; // Rock
                    else
                        alphaMaps[y, x, 4] = 1f; // Peak
                }
                
                pixelsPainted++;
            }
        }
        
        // Apply to terrain - this paints every pixel
        td.SetAlphamaps(0, 0, alphaMaps);
        
        Debug.Log($"[TerrainPainter] Painting complete! Painted {pixelsPainted} pixels ({alphaRes}x{alphaRes})");
    }
    
    float CalculateSlope(float[,] heights, int x, int y, int res, TerrainData td)
    {
        // Sample neighboring heights
        float h = heights[y, x];
        float hL = x > 0 ? heights[y, x - 1] : h;
        float hR = x < res - 2 ? heights[y, x + 1] : h;
        float hD = y > 0 ? heights[y - 1, x] : h;
        float hU = y < res - 2 ? heights[y + 1, x] : h;
        
        // Calculate gradient
        float dx = (hR - hL) * td.size.y;
        float dy = (hU - hD) * td.size.y;
        
        // Convert to angle
        float gradient = Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.Atan(gradient) * Mathf.Rad2Deg;
    }
    
    void EnsureTerrainLayers()
    {
        TerrainData td = terrain.terrainData;
        
        // Always recreate layers to ensure correct settings (smoothness=0, metallic=0)
        sandLayer = CreateColorLayer("Sand", sandColor);
        grassLayer = CreateColorLayer("Grass", grassColor);
        dirtLayer = CreateColorLayer("Dirt", dirtColor);
        rockLayer = CreateColorLayer("Rock", rockColor);
        peakLayer = CreateColorLayer("Peak", peakColor);
        
        // Assign to terrain
        td.terrainLayers = new TerrainLayer[] { sandLayer, grassLayer, dirtLayer, rockLayer, peakLayer };
    }
    
    TerrainLayer CreateColorLayer(string name, Color color)
    {
        #if UNITY_EDITOR
        // Create and save assets to disk for proper terrain rendering
        string folderPath = "Assets/Terrain/Layers";
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Terrain"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Terrain");
        if (!UnityEditor.AssetDatabase.IsValidFolder(folderPath))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Terrain", "Layers");
        
        string texPath = $"{folderPath}/{name}_Diffuse.asset";
        string layerPath = $"{folderPath}/{name}.terrainlayer";
        
        // Create texture asset
        Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color[] colors = new Color[64 * 64];
        for (int i = 0; i < colors.Length; i++) colors[i] = color;
        tex.SetPixels(colors);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Repeat;
        
        UnityEditor.AssetDatabase.CreateAsset(tex, texPath);
        
        // Create terrain layer asset
        TerrainLayer layer = new TerrainLayer();
        layer.diffuseTexture = tex;
        layer.tileSize = new Vector2(15, 15);
        layer.smoothness = 0f;
        layer.metallic = 0f;
        
        UnityEditor.AssetDatabase.CreateAsset(layer, layerPath);
        UnityEditor.AssetDatabase.SaveAssets();
        
        Debug.Log($"[TerrainPainter] Created layer asset '{layerPath}' color=({color.r:F2},{color.g:F2},{color.b:F2})");
        
        return UnityEditor.AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
        #else
        return null;
        #endif
    }
    
    [ContextMenu("Randomize Biomes")]
    public void RandomizeBiomes()
    {
        seed = Random.Range(0, 100000);
        PaintTerrain();
    }
}
