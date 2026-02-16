using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using System.Collections.Generic;

/// <summary>
/// THE PALE island generator.
/// Creates a ~10 sq km island with coastline, rivers, and varied terrain.
/// </summary>
public class PaleIslandGenerator : MonoBehaviour
{
    [Header("References")]
    public Terrain terrain;
    
    [Header("World")]
    public int seed = 42;
    public float maxHeight = 120f;
    
    [Header("Island Shape")]
    [Tooltip("How rough/jagged the coastline is")]
    [Range(0f, 1f)]
    public float coastComplexity = 0.5f;
    
    [Tooltip("Base radius of island (0-0.5, where 0.5 = touches edges)")]
    [Range(0.3f, 0.48f)]
    public float islandRadius = 0.42f;
    
    [Header("Terrain")]
    [Tooltip("0 = mostly flat, 1 = very mountainous")]
    [Range(0f, 1f)]
    public float roughness = 0.35f;
    
    [Tooltip("How much flat/buildable land")]
    [Range(0.3f, 0.7f)]
    public float flatLandAmount = 0.5f;
    
    [Header("Mountains")]
    [Range(0, 4)]
    public int majorPeaks = 2;
    
    [Range(0.06f, 0.18f)]
    public float peakSize = 0.1f;
    
    [Header("Rivers")]
    [Range(0, 8)]
    public int riverCount = 4;
    
    [Tooltip("How wide rivers carve")]
    [Range(20f, 80f)]
    public float riverWidth = 40f;
    
    [Tooltip("How deep rivers cut")]
    [Range(0.3f, 0.9f)]
    public float riverDepth = 0.6f;
    
    [Header("Lakes")]
    [Range(0, 5)]
    public int lakeCount = 2;
    
    [Range(0.02f, 0.08f)]
    public float lakeSize = 0.04f;
    
    // Internal
    private System.Random rng;
    private const int WORLD_SIZE = 3200;
    private const int RES = 2049;
    
    private Vector2[] peaks;
    private List<List<Vector2>> rivers;
    private Vector2[] lakes;
    private float[,] islandMask;
    
    [ContextMenu("Generate Island")]
    public void GenerateIsland()
    {
        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
            if (terrain == null)
            {
                Debug.LogError("[PaleIsland] No terrain!");
                return;
            }
        }
        
        rng = new System.Random(seed);
        
        Debug.Log($"[PaleIsland] Generating island (seed: {seed})...");
        float startTime = Time.realtimeSinceStartup;
        
        // Setup terrain
        TerrainData td = terrain.terrainData;
        td.heightmapResolution = RES;
        td.size = new Vector3(WORLD_SIZE, maxHeight, WORLD_SIZE);
        
        // Generate island mask (defines land vs water)
        GenerateIslandMask();
        
        // Place features
        PlacePeaks();
        PlaceLakes();
        
        // Generate base heightmap
        float[,] heights = GenerateHeightmap();
        
        // Generate rivers (flow from high to coast)
        GenerateRivers(heights);
        
        // Apply rivers to heightmap
        ApplyRivers(heights);
        
        // Apply to terrain
        td.SetHeights(0, 0, heights);
        
        // Rebake NavMesh to match new terrain
        BakeNavMesh();
        
        Debug.Log($"[PaleIsland] Done in {Time.realtimeSinceStartup - startTime:F2}s");
    }
    
    void GenerateIslandMask()
    {
        islandMask = new float[RES, RES];
        
        Vector2 center = new Vector2(0.5f, 0.5f);
        Vector2 noiseOff = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        
        for (int y = 0; y < RES; y++)
        {
            for (int x = 0; x < RES; x++)
            {
                float nx = x / (float)(RES - 1);
                float ny = y / (float)(RES - 1);
                
                // Distance from center
                float dist = Vector2.Distance(new Vector2(nx, ny), center);
                
                // Add noise to coastline
                float angle = Mathf.Atan2(ny - 0.5f, nx - 0.5f);
                float coastNoise = Noise(nx, ny, noiseOff, 200f) * coastComplexity * 0.15f;
                coastNoise += Noise(nx, ny, noiseOff + Vector2.one * 500, 80f) * coastComplexity * 0.08f;
                
                float adjustedRadius = islandRadius + coastNoise;
                
                // Create mask (1 = land, 0 = water)
                if (dist < adjustedRadius - 0.03f)
                {
                    islandMask[x, y] = 1f;
                }
                else if (dist < adjustedRadius)
                {
                    // Beach/shore gradient
                    float t = (adjustedRadius - dist) / 0.03f;
                    islandMask[x, y] = t;
                }
                else
                {
                    islandMask[x, y] = 0f;
                }
            }
        }
    }
    
    void PlacePeaks()
    {
        peaks = new Vector2[majorPeaks];
        
        for (int i = 0; i < majorPeaks; i++)
        {
            int attempts = 50;
            Vector2 pos = Vector2.zero;
            
            for (int a = 0; a < attempts; a++)
            {
                // Place in interior (not too close to coast)
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = 0.1f + (float)rng.NextDouble() * (islandRadius - 0.2f);
                pos = new Vector2(0.5f + Mathf.Cos(angle) * dist, 0.5f + Mathf.Sin(angle) * dist);
                
                // Check distance from other peaks
                bool valid = true;
                for (int j = 0; j < i; j++)
                {
                    if (Vector2.Distance(pos, peaks[j]) < 0.25f)
                    {
                        valid = false;
                        break;
                    }
                }
                if (valid) break;
            }
            
            peaks[i] = pos;
        }
    }
    
    void PlaceLakes()
    {
        lakes = new Vector2[lakeCount];
        
        for (int i = 0; i < lakeCount; i++)
        {
            int attempts = 30;
            
            for (int a = 0; a < attempts; a++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = 0.1f + (float)rng.NextDouble() * (islandRadius - 0.15f);
                lakes[i] = new Vector2(0.5f + Mathf.Cos(angle) * dist, 0.5f + Mathf.Sin(angle) * dist);
                
                // Don't place on peaks
                bool valid = true;
                for (int j = 0; j < majorPeaks; j++)
                {
                    if (Vector2.Distance(lakes[i], peaks[j]) < peakSize * 2f)
                    {
                        valid = false;
                        break;
                    }
                }
                if (valid) break;
            }
        }
    }
    
    float[,] GenerateHeightmap()
    {
        float[,] heights = new float[RES, RES];
        
        Vector2 baseOff = RandOffset();
        Vector2 hillOff = RandOffset();
        Vector2 detailOff = RandOffset();
        Vector2 flatOff = RandOffset();
        
        for (int y = 0; y < RES; y++)
        {
            for (int x = 0; x < RES; x++)
            {
                float nx = x / (float)(RES - 1);
                float ny = y / (float)(RES - 1);
                
                float mask = islandMask[x, y];
                
                if (mask <= 0)
                {
                    // Water
                    heights[x, y] = 0f;
                    continue;
                }
                
                // Distance from center (interior = higher base)
                float distFromCenter = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f));
                float interiorBonus = 1f - (distFromCenter / islandRadius);
                interiorBonus = Mathf.Clamp01(interiorBonus);
                
                // Base elevation
                float baseHeight = 0.03f + interiorBonus * 0.1f;
                
                // Flat area mask
                float flatNoise = Noise(nx, ny, flatOff, 300f);
                bool isFlat = flatNoise < (flatLandAmount - 0.5f) * 2f;
                
                // Hills/variation
                float hillNoise = Noise(nx, ny, hillOff, 150f);
                hillNoise = (hillNoise + 1f) * 0.5f;
                
                float height;
                if (isFlat)
                {
                    height = baseHeight + hillNoise * 0.03f;
                }
                else
                {
                    float variation = Noise(nx, ny, baseOff, 250f);
                    variation = (variation + 1f) * 0.5f;
                    height = baseHeight + variation * roughness * 0.2f + hillNoise * roughness * 0.1f;
                }
                
                // Peaks
                for (int i = 0; i < majorPeaks; i++)
                {
                    float peakDist = Vector2.Distance(new Vector2(nx, ny), peaks[i]);
                    if (peakDist < peakSize * 2f)
                    {
                        float t;
                        if (peakDist < peakSize)
                        {
                            t = 1f - (peakDist / peakSize);
                            t = Mathf.Pow(t, 1.2f);
                            float peakHeight = 0.5f + t * 0.45f;
                            height = Mathf.Max(height, peakHeight);
                        }
                        else
                        {
                            t = 1f - ((peakDist - peakSize) / peakSize);
                            t = t * t;
                            height = Mathf.Max(height, height + t * 0.15f);
                        }
                    }
                }
                
                // Lakes (depressions)
                for (int i = 0; i < lakeCount; i++)
                {
                    float lakeDist = Vector2.Distance(new Vector2(nx, ny), lakes[i]);
                    if (lakeDist < lakeSize)
                    {
                        float t = 1f - (lakeDist / lakeSize);
                        t = Mathf.Pow(t, 0.7f);
                        height = Mathf.Lerp(height, 0.01f, t);
                    }
                }
                
                // Detail
                float detail = Noise(nx, ny, detailOff, 40f);
                height += detail * 0.01f;
                
                // Apply island mask (fade at coast)
                height *= mask;
                
                heights[x, y] = Mathf.Clamp01(height);
            }
        }
        
        return heights;
    }
    
    void GenerateRivers(float[,] heights)
    {
        rivers = new List<List<Vector2>>();
        
        for (int r = 0; r < riverCount; r++)
        {
            // Start from a high point (near peaks or interior highlands)
            Vector2 start;
            if (r < majorPeaks && majorPeaks > 0)
            {
                // Start near a peak
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                start = peaks[r % majorPeaks] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * peakSize * 1.5f;
            }
            else
            {
                // Start from random interior point
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)rng.NextDouble() * islandRadius * 0.5f;
                start = new Vector2(0.5f + Mathf.Cos(angle) * dist, 0.5f + Mathf.Sin(angle) * dist);
            }
            
            // Flow downhill to coast
            List<Vector2> river = new List<Vector2>();
            river.Add(start);
            
            Vector2 current = start;
            int maxSteps = 100;
            
            for (int step = 0; step < maxSteps; step++)
            {
                // Find lowest neighbor
                Vector2 best = current;
                float bestHeight = GetHeightAt(heights, current);
                
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI * 0.25f;
                    Vector2 neighbor = current + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.02f;
                    
                    // Add some randomness to prevent straight lines
                    neighbor += new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 0.01f;
                    
                    float h = GetHeightAt(heights, neighbor);
                    float mask = GetMaskAt(neighbor);
                    
                    if (h < bestHeight && mask > 0)
                    {
                        bestHeight = h;
                        best = neighbor;
                    }
                }
                
                // Check if we reached the coast
                float currentMask = GetMaskAt(best);
                if (currentMask < 0.3f || best == current)
                {
                    river.Add(best);
                    break;
                }
                
                current = best;
                river.Add(current);
            }
            
            if (river.Count > 3)
            {
                rivers.Add(river);
            }
        }
    }
    
    void ApplyRivers(float[,] heights)
    {
        foreach (var river in rivers)
        {
            for (int i = 0; i < river.Count - 1; i++)
            {
                // Carve river channel
                Vector2 a = river[i];
                Vector2 b = river[i + 1];
                
                // River gets wider toward the coast
                float progress = i / (float)river.Count;
                float width = riverWidth * (0.5f + progress * 0.5f);
                
                // Carve in heightmap
                int minX = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - 0.05f) * RES));
                int maxX = Mathf.Min(RES - 1, (int)((Mathf.Max(a.x, b.x) + 0.05f) * RES));
                int minY = Mathf.Max(0, (int)((Mathf.Min(a.y, b.y) - 0.05f) * RES));
                int maxY = Mathf.Min(RES - 1, (int)((Mathf.Max(a.y, b.y) + 0.05f) * RES));
                
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float nx = x / (float)(RES - 1);
                        float ny = y / (float)(RES - 1);
                        
                        float dist = DistToSegment(new Vector2(nx, ny), a, b) * WORLD_SIZE;
                        
                        if (dist < width)
                        {
                            float influence = 1f - (dist / width);
                            influence = Mathf.Pow(influence, 1.5f);
                            
                            float riverFloor = heights[x, y] * (1f - riverDepth);
                            riverFloor = Mathf.Max(0.005f, riverFloor);
                            
                            heights[x, y] = Mathf.Lerp(heights[x, y], riverFloor, influence);
                        }
                    }
                }
            }
        }
    }
    
    float GetHeightAt(float[,] heights, Vector2 pos)
    {
        int x = Mathf.Clamp((int)(pos.x * (RES - 1)), 0, RES - 1);
        int y = Mathf.Clamp((int)(pos.y * (RES - 1)), 0, RES - 1);
        return heights[x, y];
    }
    
    float GetMaskAt(Vector2 pos)
    {
        int x = Mathf.Clamp((int)(pos.x * (RES - 1)), 0, RES - 1);
        int y = Mathf.Clamp((int)(pos.y * (RES - 1)), 0, RES - 1);
        return islandMask[x, y];
    }
    
    float Noise(float nx, float ny, Vector2 offset, float scale)
    {
        float x = (nx * WORLD_SIZE + offset.x) / scale;
        float y = (ny * WORLD_SIZE + offset.y) / scale;
        
        float value = 0f;
        float amp = 1f;
        float freq = 1f;
        float max = 0f;
        
        for (int i = 0; i < 4; i++)
        {
            value += Mathf.PerlinNoise(x * freq, y * freq) * amp;
            max += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        
        return (value / max) * 2f - 1f;
    }
    
    Vector2 RandOffset()
    {
        return new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
    }
    
    float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (Vector2.Dot(ab, ab) + 0.0001f));
        return Vector2.Distance(p, a + ab * t);
    }
    
    [ContextMenu("Randomize")]
    public void Randomize()
    {
        seed = Random.Range(0, 100000);
        GenerateIsland();
    }
    
    #if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (rivers == null) return;
        
        // Draw rivers
        Gizmos.color = Color.blue;
        foreach (var river in rivers)
        {
            for (int i = 0; i < river.Count - 1; i++)
            {
                Vector3 a = new Vector3(river[i].x * WORLD_SIZE, 30, river[i].y * WORLD_SIZE);
                Vector3 b = new Vector3(river[i + 1].x * WORLD_SIZE, 30, river[i + 1].y * WORLD_SIZE);
                Gizmos.DrawLine(a, b);
            }
        }
        
        // Draw peaks
        Gizmos.color = Color.red;
        if (peaks != null)
        {
            foreach (var peak in peaks)
            {
                Gizmos.DrawWireSphere(new Vector3(peak.x * WORLD_SIZE, 80, peak.y * WORLD_SIZE), peakSize * WORLD_SIZE);
            }
        }
        
        // Draw lakes
        Gizmos.color = Color.cyan;
        if (lakes != null)
        {
            foreach (var lake in lakes)
            {
                Gizmos.DrawWireSphere(new Vector3(lake.x * WORLD_SIZE, 10, lake.y * WORLD_SIZE), lakeSize * WORLD_SIZE);
            }
        }
    }
    #endif
    
    /// <summary>
    /// Bake NavMesh on the terrain so it matches the current heightmap.
    /// Uses PhysicsColliders so wall MeshColliders block the NavMesh
    /// while doorways (no collider) stay open.
    /// </summary>
    public void BakeNavMesh()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = gameObject.AddComponent<NavMeshSurface>();
        
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        
        Debug.Log("[PaleIsland] NavMesh baked to match terrain");
    }
}
