using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// THE PALE terrain generator.
/// Uses gradients and conditions to create varied, gameplay-friendly terrain.
/// Heightmap for base terrain + mesh placement for 3D features.
/// </summary>
public class PaleTerrainGenerator : MonoBehaviour
{
    [Header("References")]
    public Terrain terrain;
    
    [Header("World")]
    public int seed = 42;
    [Tooltip("Fixed at 3.2km x 3.2km (~10 sq km)")]
    public readonly int worldSize = 3200;
    public float maxHeight = 150f;
    
    [Header("Elevation Gradient (South to North)")]
    [Tooltip("Height at southern coast (0-1)")]
    public float coastElevation = 0.02f;
    [Tooltip("Height at central lowlands (0-1)")]
    public float lowlandElevation = 0.08f;
    [Tooltip("Height at midlands (0-1)")]
    public float midlandElevation = 0.2f;
    [Tooltip("Height at northern mountains (0-1)")]
    public float mountainElevation = 0.7f;
    
    [Header("Flatness Gradient")]
    [Tooltip("How flat the south is (1 = perfectly flat)")]
    [Range(0f, 1f)] public float southFlatness = 0.85f;
    [Tooltip("How flat the north is")]
    [Range(0f, 1f)] public float northFlatness = 0.15f;
    
    [Header("The Sanctum (Central Landmark)")]
    public bool generateSanctum = true;
    [Tooltip("X position (0-1, 0.5 = center)")]
    [Range(0.3f, 0.7f)] public float sanctumX = 0.5f;
    [Tooltip("Y position (0-1, higher = more north)")]
    [Range(0.5f, 0.85f)] public float sanctumY = 0.72f;
    [Tooltip("Radius of the mountain")]
    [Range(0.05f, 0.2f)] public float sanctumRadius = 0.12f;
    [Tooltip("Peak height (0-1)")]
    [Range(0.6f, 1f)] public float sanctumPeak = 0.95f;
    
    [Header("Mountain Barrier (North)")]
    public bool generateMountainBarrier = true;
    [Tooltip("Where mountains start (0-1 from south)")]
    [Range(0.7f, 0.95f)] public float mountainStart = 0.82f;
    
    [Header("Valleys")]
    public bool carveValleys = true;
    [Range(1, 8)] public int valleyCount = 4;
    [Tooltip("How wide valleys are (meters)")]
    public float valleyWidth = 80f;
    [Tooltip("How deep valleys cut")]
    [Range(0f, 1f)] public float valleyDepth = 0.6f;
    
    [Header("Noise Settings")]
    public float primaryNoiseScale = 400f;
    public float secondaryNoiseScale = 150f;
    public float detailNoiseScale = 50f;
    [Range(0f, 1f)] public float detailStrength = 0.15f;
    
    [Header("Terrain Variety")]
    [Tooltip("Creates pockets of different terrain types")]
    public float varietyScale = 300f;
    [Tooltip("How much variety affects terrain")]
    [Range(0f, 1f)] public float varietyStrength = 0.3f;
    
    [Header("Feature Placement")]
    public bool placeFeatures = true;
    public GameObject[] rockFormations;
    public GameObject[] overhangs;
    public GameObject[] cairns;
    public GameObject[] miscFeatures;
    
    private System.Random rng;
    private List<Vector2[]> valleyPaths;
    
    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
            if (terrain == null)
            {
                Debug.LogError("[PaleTerrain] No terrain found!");
                return;
            }
        }
        
        rng = new System.Random(seed);
        
        Debug.Log($"[PaleTerrain] Generating world (seed: {seed})...");
        float startTime = Time.realtimeSinceStartup;
        
        // Setup terrain
        TerrainData td = terrain.terrainData;
        td.heightmapResolution = 2049;
        td.size = new Vector3(worldSize, maxHeight, worldSize);
        
        // Generate valleys first (we need their paths for terrain carving)
        if (carveValleys)
        {
            GenerateValleyPaths();
        }
        
        // Generate heightmap
        float[,] heights = GenerateHeightmap(2049);
        td.SetHeights(0, 0, heights);
        
        float elapsed = Time.realtimeSinceStartup - startTime;
        Debug.Log($"[PaleTerrain] Terrain complete in {elapsed:F2}s");
        
        // Place 3D features
        if (placeFeatures && (rockFormations?.Length > 0 || overhangs?.Length > 0 || cairns?.Length > 0))
        {
            PlaceFeatures();
        }
    }
    
    float[,] GenerateHeightmap(int resolution)
    {
        float[,] heights = new float[resolution, resolution];
        
        // Pre-generate noise offsets
        Vector2 primaryOffset = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        Vector2 secondaryOffset = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        Vector2 detailOffset = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        Vector2 varietyOffset = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
        
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // Normalized coordinates (0-1)
                float nx = x / (float)(resolution - 1);
                float ny = y / (float)(resolution - 1);
                
                // === 1. BASE ELEVATION GRADIENT ===
                float baseElevation = GetBaseElevation(ny);
                
                // === 2. FLATNESS (how much noise affects this point) ===
                float flatness = Mathf.Lerp(southFlatness, northFlatness, ny);
                float noiseInfluence = 1f - flatness;
                
                // === 3. PRIMARY NOISE (large landforms) ===
                float primaryNoise = SampleNoise(nx, ny, primaryOffset, primaryNoiseScale);
                primaryNoise = (primaryNoise + 1f) / 2f; // 0-1
                
                // === 4. SECONDARY NOISE (medium features) ===
                float secondaryNoise = SampleNoise(nx, ny, secondaryOffset, secondaryNoiseScale);
                secondaryNoise = (secondaryNoise + 1f) / 2f;
                
                // === 5. VARIETY NOISE (terrain type pockets) ===
                float variety = SampleNoise(nx, ny, varietyOffset, varietyScale);
                variety = (variety + 1f) / 2f;
                
                // === 6. COMBINE BASE + NOISE ===
                float height = baseElevation;
                
                // Add noise based on flatness
                float noiseContribution = primaryNoise * 0.6f + secondaryNoise * 0.4f;
                noiseContribution = (noiseContribution - 0.5f) * noiseInfluence * 0.3f;
                height += noiseContribution;
                
                // Add variety (creates different terrain "feels")
                if (variety > 0.6f && noiseInfluence > 0.3f)
                {
                    // Rocky/hilly pockets
                    float rockyNoise = Mathf.Abs(SampleNoise(nx, ny, primaryOffset + Vector2.one * 500, 80f));
                    height += rockyNoise * varietyStrength * noiseInfluence * 0.15f;
                }
                else if (variety < 0.3f && noiseInfluence > 0.2f)
                {
                    // Extra flat pockets (good for settlements)
                    height = Mathf.Lerp(height, baseElevation, 0.5f);
                }
                
                // === 7. THE SANCTUM ===
                if (generateSanctum)
                {
                    height = ApplySanctum(nx, ny, height);
                }
                
                // === 8. MOUNTAIN BARRIER ===
                if (generateMountainBarrier && ny > mountainStart)
                {
                    height = ApplyMountainBarrier(nx, ny, height, primaryOffset);
                }
                
                // === 9. VALLEY CARVING ===
                if (carveValleys && valleyPaths != null)
                {
                    height = ApplyValleys(nx, ny, height);
                }
                
                // === 10. DETAIL NOISE ===
                float detail = SampleNoise(nx, ny, detailOffset, detailNoiseScale);
                height += detail * detailStrength * 0.05f;
                
                // === 11. COASTLINE (force sea level at very south) ===
                if (ny < 0.05f)
                {
                    float coastBlend = ny / 0.05f;
                    height = Mathf.Lerp(0.005f, height, coastBlend);
                }
                
                heights[x, y] = Mathf.Clamp01(height);
            }
        }
        
        return heights;
    }
    
    float GetBaseElevation(float ny)
    {
        // Smooth gradient from south to north with distinct zones
        if (ny < 0.15f)
        {
            // Coast zone
            return Mathf.Lerp(coastElevation, lowlandElevation, ny / 0.15f);
        }
        else if (ny < 0.45f)
        {
            // Lowlands (largest zone, mostly flat)
            float t = (ny - 0.15f) / 0.3f;
            return Mathf.Lerp(lowlandElevation, lowlandElevation + 0.05f, t);
        }
        else if (ny < 0.7f)
        {
            // Midlands (gradual rise)
            float t = (ny - 0.45f) / 0.25f;
            return Mathf.Lerp(lowlandElevation + 0.05f, midlandElevation, t);
        }
        else if (ny < mountainStart)
        {
            // Highlands (steeper)
            float t = (ny - 0.7f) / (mountainStart - 0.7f);
            return Mathf.Lerp(midlandElevation, midlandElevation + 0.15f, t);
        }
        else
        {
            // Mountains
            float t = (ny - mountainStart) / (1f - mountainStart);
            return Mathf.Lerp(midlandElevation + 0.15f, mountainElevation, t * t);
        }
    }
    
    float ApplySanctum(float nx, float ny, float currentHeight)
    {
        Vector2 sanctumPos = new Vector2(sanctumX, sanctumY);
        float dist = Vector2.Distance(new Vector2(nx, ny), sanctumPos);
        
        if (dist < sanctumRadius * 2f)
        {
            if (dist < sanctumRadius)
            {
                // Main peak
                float t = 1f - (dist / sanctumRadius);
                t = Mathf.Pow(t, 1.2f); // Sharper peak
                float peakHeight = Mathf.Lerp(midlandElevation + 0.1f, sanctumPeak, t);
                return Mathf.Max(currentHeight, peakHeight);
            }
            else
            {
                // Foothills
                float t = 1f - ((dist - sanctumRadius) / sanctumRadius);
                t = t * t;
                float footHeight = currentHeight + t * 0.2f;
                return Mathf.Max(currentHeight, footHeight);
            }
        }
        
        return currentHeight;
    }
    
    float ApplyMountainBarrier(float nx, float ny, float currentHeight, Vector2 noiseOffset)
    {
        float t = (ny - mountainStart) / (1f - mountainStart);
        
        // Vary the mountain wall with noise
        float mountainNoise = SampleNoise(nx, ny, noiseOffset + Vector2.one * 999, 150f);
        mountainNoise = (mountainNoise + 1f) / 2f;
        
        // Create peaks and valleys in the barrier
        float peakPattern = Mathf.Sin(nx * Mathf.PI * 6f) * 0.5f + 0.5f;
        peakPattern = Mathf.Lerp(peakPattern, mountainNoise, 0.6f);
        
        float barrierHeight = mountainElevation * (0.7f + peakPattern * 0.3f);
        float blendedHeight = Mathf.Lerp(currentHeight, barrierHeight, t * t);
        
        // Add ridged noise for mountain texture
        float ridge = Mathf.Abs(SampleNoise(nx, ny, noiseOffset + Vector2.one * 1500, 60f));
        blendedHeight += ridge * t * 0.15f;
        
        return blendedHeight;
    }
    
    void GenerateValleyPaths()
    {
        valleyPaths = new List<Vector2[]>();
        
        for (int v = 0; v < valleyCount; v++)
        {
            List<Vector2> path = new List<Vector2>();
            
            // Start from southern lowlands
            float startX = 0.15f + (float)rng.NextDouble() * 0.7f;
            path.Add(new Vector2(startX, 0.1f));
            
            // Wander northward
            float currentX = startX;
            float currentY = 0.1f;
            
            while (currentY < 0.85f)
            {
                currentY += 0.08f + (float)rng.NextDouble() * 0.06f;
                currentX += ((float)rng.NextDouble() - 0.5f) * 0.15f;
                currentX = Mathf.Clamp(currentX, 0.1f, 0.9f);
                
                path.Add(new Vector2(currentX, currentY));
            }
            
            valleyPaths.Add(path.ToArray());
        }
    }
    
    float ApplyValleys(float nx, float ny, float currentHeight)
    {
        float maxInfluence = 0f;
        Vector2 point = new Vector2(nx, ny);
        
        foreach (var path in valleyPaths)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                float dist = DistanceToSegment(point, path[i], path[i + 1]);
                float normalizedDist = dist * worldSize; // Convert to meters
                
                if (normalizedDist < valleyWidth)
                {
                    float influence = 1f - (normalizedDist / valleyWidth);
                    influence = Mathf.Pow(influence, 2f); // Smooth falloff
                    maxInfluence = Mathf.Max(maxInfluence, influence);
                }
            }
        }
        
        if (maxInfluence > 0)
        {
            // Carve valley - lower the terrain and flatten it
            float valleyFloor = Mathf.Max(0.01f, currentHeight * (1f - valleyDepth));
            return Mathf.Lerp(currentHeight, valleyFloor, maxInfluence);
        }
        
        return currentHeight;
    }
    
    float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        Vector2 ap = p - a;
        float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Vector2.Dot(ab, ab));
        Vector2 closest = a + ab * t;
        return Vector2.Distance(p, closest);
    }
    
    float SampleNoise(float nx, float ny, Vector2 offset, float scale)
    {
        float x = (nx * worldSize + offset.x) / scale;
        float y = (ny * worldSize + offset.y) / scale;
        
        // Multi-octave noise
        float value = 0f;
        float amplitude = 1f;
        float frequency = 1f;
        float maxValue = 0f;
        
        for (int i = 0; i < 4; i++)
        {
            value += Mathf.PerlinNoise(x * frequency, y * frequency) * amplitude;
            maxValue += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        
        return (value / maxValue) * 2f - 1f; // -1 to 1
    }
    
    void PlaceFeatures()
    {
        Debug.Log("[PaleTerrain] Feature placement not yet implemented - need asset references");
        // TODO: Implement when we have the Blender assets imported
        // Will place overhangs, cairns, rock formations based on terrain conditions
    }
    
    [ContextMenu("Randomize Seed")]
    public void RandomizeSeed()
    {
        seed = Random.Range(0, 100000);
        GenerateTerrain();
    }
    
    #if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (terrain == null) return;
        
        // Draw Sanctum location
        if (generateSanctum)
        {
            Vector3 sanctumWorld = new Vector3(
                sanctumX * worldSize,
                maxHeight * sanctumPeak,
                sanctumY * worldSize
            );
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(sanctumWorld, sanctumRadius * worldSize);
        }
        
        // Draw valley paths
        if (valleyPaths != null)
        {
            Gizmos.color = Color.blue;
            foreach (var path in valleyPaths)
            {
                for (int i = 0; i < path.Length - 1; i++)
                {
                    Vector3 a = new Vector3(path[i].x * worldSize, 50, path[i].y * worldSize);
                    Vector3 b = new Vector3(path[i + 1].x * worldSize, 50, path[i + 1].y * worldSize);
                    Gizmos.DrawLine(a, b);
                }
            }
        }
    }
    #endif
}
