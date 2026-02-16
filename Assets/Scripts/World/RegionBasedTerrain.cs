using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Region-based terrain generator inspired by Morrowind's world design.
/// Creates distinct biome regions with appropriate terrain for each.
/// </summary>
public class RegionBasedTerrain : MonoBehaviour
{
    [Header("World")]
    public Terrain terrain;
    public int seed = 42;
    
    [Header("Height Settings")]
    public float maxHeight = 120f;
    
    [Header("The Sanctum (Central Landmark)")]
    [Tooltip("Position of the God's sanctum mountain (0-1 normalized)")]
    public Vector2 sanctumPosition = new Vector2(0.5f, 0.7f);
    public float sanctumRadius = 0.15f;
    public float sanctumHeight = 1f; // Tallest point
    
    [Header("Region Weights")]
    [Range(0f, 1f)] public float coastSize = 0.25f;      // Southern coast
    [Range(0f, 1f)] public float plainsSize = 0.3f;      // Central buildable area
    [Range(0f, 1f)] public float highlandsSize = 0.2f;   // Rolling hills
    [Range(0f, 1f)] public float mountainsSize = 0.15f;  // Northern barrier
    
    [Header("Debug")]
    public bool showRegionColors = false;
    
    // Region types
    public enum Region
    {
        PaleCoast,      // Flat, coastal, starter area
        CentralPlains,  // Mostly flat, for settlements
        FungalReaches,  // Bumpy, organic
        Highlands,      // Rolling hills
        Ashlands,       // Volcanic, harsh
        CrystalWastes,  // Jagged, magical
        Mountains,      // Barrier mountains
        Sanctum         // The God's domain
    }
    
    private System.Random rng;
    private Vector2[] regionCenters;
    private Region[] regionTypes;
    private int regionCount = 12;
    
    [ContextMenu("Generate World")]
    public void GenerateWorld()
    {
        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
            if (terrain == null)
            {
                Debug.LogError("No terrain assigned!");
                return;
            }
        }
        
        rng = new System.Random(seed);
        
        // Setup terrain data
        TerrainData td = terrain.terrainData;
        int resolution = 2049; // Fixed for 10 sq km
        td.heightmapResolution = resolution;
        td.size = new Vector3(3200, maxHeight, 3200);
        
        Debug.Log($"[RegionTerrain] Generating world with seed {seed}...");
        
        // Generate region layout
        GenerateRegions();
        
        // Generate heightmap
        float[,] heights = GenerateHeightmap(resolution);
        td.SetHeights(0, 0, heights);
        
        Debug.Log($"[RegionTerrain] World generation complete!");
    }
    
    void GenerateRegions()
    {
        // Create region centers using relaxed Poisson distribution
        regionCenters = new Vector2[regionCount];
        regionTypes = new Region[regionCount];
        
        // Place regions with some structure
        // South = coast, Center = plains, North = mountains, etc.
        
        int idx = 0;
        
        // Coastal regions (south)
        regionCenters[idx] = new Vector2(0.2f, 0.1f);
        regionTypes[idx++] = Region.PaleCoast;
        
        regionCenters[idx] = new Vector2(0.5f, 0.12f);
        regionTypes[idx++] = Region.PaleCoast;
        
        regionCenters[idx] = new Vector2(0.8f, 0.1f);
        regionTypes[idx++] = Region.PaleCoast;
        
        // Central plains (middle) - main settlement area
        regionCenters[idx] = new Vector2(0.35f, 0.35f);
        regionTypes[idx++] = Region.CentralPlains;
        
        regionCenters[idx] = new Vector2(0.65f, 0.35f);
        regionTypes[idx++] = Region.CentralPlains;
        
        regionCenters[idx] = new Vector2(0.5f, 0.45f);
        regionTypes[idx++] = Region.CentralPlains;
        
        // Specialized biomes (sides)
        regionCenters[idx] = new Vector2(0.15f, 0.5f);
        regionTypes[idx++] = Region.FungalReaches;
        
        regionCenters[idx] = new Vector2(0.85f, 0.5f);
        regionTypes[idx++] = Region.CrystalWastes;
        
        // Highlands (mid-north)
        regionCenters[idx] = new Vector2(0.3f, 0.65f);
        regionTypes[idx++] = Region.Highlands;
        
        regionCenters[idx] = new Vector2(0.7f, 0.65f);
        regionTypes[idx++] = Region.Ashlands;
        
        // Northern mountains (barrier)
        regionCenters[idx] = new Vector2(0.25f, 0.88f);
        regionTypes[idx++] = Region.Mountains;
        
        regionCenters[idx] = new Vector2(0.75f, 0.88f);
        regionTypes[idx++] = Region.Mountains;
        
        // Add some randomness to positions
        for (int i = 0; i < regionCount; i++)
        {
            float jitter = 0.08f;
            regionCenters[i].x += (float)(rng.NextDouble() * 2 - 1) * jitter;
            regionCenters[i].y += (float)(rng.NextDouble() * 2 - 1) * jitter;
            regionCenters[i].x = Mathf.Clamp01(regionCenters[i].x);
            regionCenters[i].y = Mathf.Clamp01(regionCenters[i].y);
        }
    }
    
    float[,] GenerateHeightmap(int resolution)
    {
        float[,] heights = new float[resolution, resolution];
        
        // Pre-generate noise offsets
        Vector2 baseOffset = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float nx = x / (float)(resolution - 1);
                float ny = y / (float)(resolution - 1);
                
                // Determine which region this point belongs to
                Region region = GetRegionAt(nx, ny, out float regionBlend);
                
                // Get base height for this region
                float height = GetRegionHeight(region, nx, ny, baseOffset);
                
                // Blend with neighbors for smooth transitions
                height = BlendWithNeighbors(nx, ny, height, baseOffset);
                
                // Add the Sanctum (central mountain/landmark)
                height = AddSanctum(nx, ny, height);
                
                // Add region-specific detail
                height += GetRegionDetail(region, nx, ny, baseOffset);
                
                heights[x, y] = Mathf.Clamp01(height);
            }
        }
        
        return heights;
    }
    
    Region GetRegionAt(float nx, float ny, out float blend)
    {
        // Find closest region center
        float minDist = float.MaxValue;
        float secondDist = float.MaxValue;
        int closest = 0;
        
        for (int i = 0; i < regionCount; i++)
        {
            float dist = Vector2.Distance(new Vector2(nx, ny), regionCenters[i]);
            if (dist < minDist)
            {
                secondDist = minDist;
                minDist = dist;
                closest = i;
            }
            else if (dist < secondDist)
            {
                secondDist = dist;
            }
        }
        
        // Blend factor for smooth transitions
        blend = Mathf.Clamp01((secondDist - minDist) / 0.15f);
        
        return regionTypes[closest];
    }
    
    float GetRegionHeight(Region region, float nx, float ny, Vector2 offset)
    {
        float baseNoise = SampleNoise(nx, ny, offset, 0.3f);
        
        switch (region)
        {
            case Region.PaleCoast:
                // Very flat, slight undulation, low elevation
                return 0.02f + baseNoise * 0.03f;
                
            case Region.CentralPlains:
                // Mostly flat with gentle variation, good for building
                return 0.08f + baseNoise * 0.06f;
                
            case Region.FungalReaches:
                // Low to medium, bumpy
                float fungalNoise = SampleNoise(nx, ny, offset + Vector2.one * 100, 0.15f);
                return 0.1f + baseNoise * 0.08f + Mathf.Abs(fungalNoise) * 0.1f;
                
            case Region.Highlands:
                // Rolling hills, medium elevation
                float hillNoise = SampleNoise(nx, ny, offset + Vector2.one * 200, 0.2f);
                return 0.15f + baseNoise * 0.1f + hillNoise * 0.15f;
                
            case Region.Ashlands:
                // Harsh, varied, some flat areas with sudden rises
                float ashNoise = SampleNoise(nx, ny, offset + Vector2.one * 300, 0.25f);
                float flat = baseNoise < 0 ? 0.1f : 0.1f + Mathf.Pow(baseNoise, 2) * 0.3f;
                return flat + ashNoise * 0.05f;
                
            case Region.CrystalWastes:
                // Jagged, fractured
                float crystalNoise = SampleNoise(nx, ny, offset + Vector2.one * 400, 0.1f);
                return 0.12f + Mathf.Abs(crystalNoise) * 0.2f + baseNoise * 0.1f;
                
            case Region.Mountains:
                // High elevation, rugged
                float mtnNoise = SampleNoise(nx, ny, offset + Vector2.one * 500, 0.2f);
                return 0.4f + baseNoise * 0.2f + Mathf.Max(0, mtnNoise) * 0.35f;
                
            default:
                return 0.1f + baseNoise * 0.1f;
        }
    }
    
    float BlendWithNeighbors(float nx, float ny, float currentHeight, Vector2 offset)
    {
        // Sample nearby points and blend for smoother transitions
        float blendRadius = 0.05f;
        float total = currentHeight;
        int samples = 1;
        
        for (int i = 0; i < 4; i++)
        {
            float angle = i * Mathf.PI * 0.5f;
            float sx = nx + Mathf.Cos(angle) * blendRadius;
            float sy = ny + Mathf.Sin(angle) * blendRadius;
            
            if (sx >= 0 && sx <= 1 && sy >= 0 && sy <= 1)
            {
                Region neighborRegion = GetRegionAt(sx, sy, out _);
                total += GetRegionHeight(neighborRegion, sx, sy, offset);
                samples++;
            }
        }
        
        return Mathf.Lerp(currentHeight, total / samples, 0.3f);
    }
    
    float AddSanctum(float nx, float ny, float currentHeight)
    {
        // Distance to sanctum center
        float dist = Vector2.Distance(new Vector2(nx, ny), sanctumPosition);
        
        if (dist < sanctumRadius)
        {
            // Create mountain peak
            float t = 1f - (dist / sanctumRadius);
            t = Mathf.Pow(t, 1.5f); // Shape the falloff
            
            float sanctumHeight = 0.7f + t * 0.3f; // Peak at top
            return Mathf.Max(currentHeight, Mathf.Lerp(currentHeight, sanctumHeight, t));
        }
        
        // Foothills around sanctum
        if (dist < sanctumRadius * 2f)
        {
            float t = 1f - ((dist - sanctumRadius) / sanctumRadius);
            t = t * t;
            return Mathf.Lerp(currentHeight, currentHeight + 0.15f, t);
        }
        
        return currentHeight;
    }
    
    float GetRegionDetail(Region region, float nx, float ny, Vector2 offset)
    {
        // Add small-scale detail based on region
        float detail = SampleNoise(nx, ny, offset + Vector2.one * 1000, 0.02f);
        
        switch (region)
        {
            case Region.PaleCoast:
                return detail * 0.005f;
            case Region.CentralPlains:
                return detail * 0.008f;
            case Region.FungalReaches:
                return detail * 0.02f;
            case Region.Highlands:
                return detail * 0.015f;
            case Region.Ashlands:
                return detail * 0.012f;
            case Region.CrystalWastes:
                return detail * 0.025f;
            case Region.Mountains:
                return detail * 0.02f;
            default:
                return detail * 0.01f;
        }
    }
    
    float SampleNoise(float nx, float ny, Vector2 offset, float scale)
    {
        float x = (nx + offset.x) / scale;
        float y = (ny + offset.y) / scale;
        
        // Fractal noise
        float value = 0;
        float amplitude = 1f;
        float frequency = 1f;
        float maxValue = 0;
        
        for (int i = 0; i < 4; i++)
        {
            value += (Mathf.PerlinNoise(x * frequency, y * frequency) * 2 - 1) * amplitude;
            maxValue += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        
        return value / maxValue;
    }
    
    [ContextMenu("Randomize Seed")]
    public void RandomizeSeed()
    {
        seed = Random.Range(0, 100000);
        GenerateWorld();
    }
}
