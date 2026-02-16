using UnityEngine;

/// <summary>
/// THE PALE world generator.
/// Creates organic, game-ready terrain without directional assumptions.
/// </summary>
public class PaleWorldGenerator : MonoBehaviour
{
    [Header("References")]
    public Terrain terrain;
    
    [Header("World")]
    public int seed = 42;
    public float maxHeight = 120f;
    
    [Header("Terrain Balance")]
    [Tooltip("0 = all flat, 1 = all mountains")]
    [Range(0f, 1f)]
    public float roughness = 0.35f;
    
    [Tooltip("How much of the world should be flat/buildable")]
    [Range(0.2f, 0.8f)]
    public float flatAreaPercent = 0.5f;
    
    [Header("Mountains")]
    [Tooltip("Number of major mountain peaks")]
    [Range(0, 5)]
    public int majorPeaks = 2;
    
    [Tooltip("Size of mountain regions")]
    [Range(0.08f, 0.25f)]
    public float peakRadius = 0.12f;
    
    [Header("Valleys")]
    [Tooltip("Natural paths through terrain")]
    [Range(0, 8)]
    public int valleyCount = 3;
    
    [Range(30f, 120f)]
    public float valleyWidth = 60f;
    
    [Header("Noise")]
    public float continentScale = 600f;
    public float regionScale = 250f;
    public float hillScale = 80f;
    public float detailScale = 30f;
    
    // Internal
    private System.Random rng;
    private Vector2[] peakPositions;
    private Vector2[][] valleys;
    private const int WORLD_SIZE = 3200;
    private const int RESOLUTION = 2049;
    
    [ContextMenu("Generate World")]
    public void GenerateWorld()
    {
        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
            if (terrain == null)
            {
                Debug.LogError("[PaleWorld] No terrain!");
                return;
            }
        }
        
        rng = new System.Random(seed);
        
        Debug.Log($"[PaleWorld] Generating (seed: {seed})...");
        float startTime = Time.realtimeSinceStartup;
        
        // Setup
        TerrainData td = terrain.terrainData;
        td.heightmapResolution = RESOLUTION;
        td.size = new Vector3(WORLD_SIZE, maxHeight, WORLD_SIZE);
        
        // Place features
        PlacePeaks();
        GenerateValleys();
        
        // Generate heightmap
        float[,] heights = new float[RESOLUTION, RESOLUTION];
        
        // Noise offsets
        Vector2 continentOff = RandomOffset();
        Vector2 regionOff = RandomOffset();
        Vector2 hillOff = RandomOffset();
        Vector2 detailOff = RandomOffset();
        Vector2 flatOff = RandomOffset();
        
        for (int y = 0; y < RESOLUTION; y++)
        {
            for (int x = 0; x < RESOLUTION; x++)
            {
                float nx = x / (float)(RESOLUTION - 1);
                float ny = y / (float)(RESOLUTION - 1);
                
                // === CONTINENTAL SHAPE ===
                // Large-scale landmass shape
                float continent = Noise(nx, ny, continentOff, continentScale);
                continent = (continent + 1f) * 0.5f; // 0-1
                
                // === FLAT AREA MASK ===
                // Determines where flat areas are
                float flatMask = Noise(nx, ny, flatOff, regionScale * 1.5f);
                flatMask = (flatMask + 1f) * 0.5f;
                bool isFlat = flatMask < flatAreaPercent;
                
                // === REGION HEIGHT ===
                float region = Noise(nx, ny, regionOff, regionScale);
                region = (region + 1f) * 0.5f;
                
                // === HILLS ===
                float hills = Noise(nx, ny, hillOff, hillScale);
                hills = (hills + 1f) * 0.5f;
                
                // === COMBINE ===
                float height;
                
                if (isFlat)
                {
                    // Flat area - minimal variation
                    height = 0.05f + continent * 0.08f + hills * 0.02f;
                }
                else
                {
                    // Varied terrain
                    float baseHeight = continent * 0.15f + region * 0.2f;
                    float hillContribution = hills * roughness * 0.25f;
                    height = baseHeight + hillContribution;
                }
                
                // === MOUNTAINS ===
                height = ApplyPeaks(nx, ny, height);
                
                // === VALLEYS ===
                height = ApplyValleys(nx, ny, height);
                
                // === DETAIL ===
                float detail = Noise(nx, ny, detailOff, detailScale);
                height += detail * 0.015f;
                
                // === EDGE FALLOFF ===
                // Gentle slope to edges (optional ocean/boundary)
                float edgeDist = EdgeDistance(nx, ny);
                if (edgeDist < 0.08f)
                {
                    float edgeBlend = edgeDist / 0.08f;
                    height *= edgeBlend;
                }
                
                heights[x, y] = Mathf.Clamp01(height);
            }
        }
        
        td.SetHeights(0, 0, heights);
        
        Debug.Log($"[PaleWorld] Done in {Time.realtimeSinceStartup - startTime:F2}s");
    }
    
    void PlacePeaks()
    {
        peakPositions = new Vector2[majorPeaks];
        
        for (int i = 0; i < majorPeaks; i++)
        {
            // Place peaks away from edges and each other
            int attempts = 50;
            Vector2 pos = Vector2.zero;
            
            for (int a = 0; a < attempts; a++)
            {
                pos = new Vector2(
                    0.2f + (float)rng.NextDouble() * 0.6f,
                    0.2f + (float)rng.NextDouble() * 0.6f
                );
                
                // Check distance from other peaks
                bool valid = true;
                for (int j = 0; j < i; j++)
                {
                    if (Vector2.Distance(pos, peakPositions[j]) < 0.3f)
                    {
                        valid = false;
                        break;
                    }
                }
                
                if (valid) break;
            }
            
            peakPositions[i] = pos;
        }
    }
    
    float ApplyPeaks(float nx, float ny, float currentHeight)
    {
        float height = currentHeight;
        Vector2 pos = new Vector2(nx, ny);
        
        for (int i = 0; i < majorPeaks; i++)
        {
            float dist = Vector2.Distance(pos, peakPositions[i]);
            
            if (dist < peakRadius * 2f)
            {
                float t;
                if (dist < peakRadius)
                {
                    // Peak
                    t = 1f - (dist / peakRadius);
                    t = Mathf.Pow(t, 1.3f);
                    float peakHeight = 0.5f + t * 0.45f;
                    height = Mathf.Max(height, Mathf.Lerp(height, peakHeight, t));
                }
                else
                {
                    // Foothills
                    t = 1f - ((dist - peakRadius) / peakRadius);
                    t = t * t;
                    height = Mathf.Max(height, height + t * 0.15f);
                }
            }
        }
        
        return height;
    }
    
    void GenerateValleys()
    {
        valleys = new Vector2[valleyCount][];
        
        for (int v = 0; v < valleyCount; v++)
        {
            // Random start and end points
            Vector2 start = new Vector2(
                (float)rng.NextDouble(),
                (float)rng.NextDouble()
            );
            Vector2 end = new Vector2(
                (float)rng.NextDouble(),
                (float)rng.NextDouble()
            );
            
            // Ensure they're far enough apart
            while (Vector2.Distance(start, end) < 0.4f)
            {
                end = new Vector2(
                    (float)rng.NextDouble(),
                    (float)rng.NextDouble()
                );
            }
            
            // Create winding path
            int segments = 8;
            valleys[v] = new Vector2[segments];
            
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector2 point = Vector2.Lerp(start, end, t);
                
                // Add wander
                if (i > 0 && i < segments - 1)
                {
                    point.x += (float)(rng.NextDouble() - 0.5) * 0.15f;
                    point.y += (float)(rng.NextDouble() - 0.5) * 0.15f;
                }
                
                valleys[v][i] = point;
            }
        }
    }
    
    float ApplyValleys(float nx, float ny, float currentHeight)
    {
        if (valleys == null) return currentHeight;
        
        float minInfluence = 0f;
        Vector2 pos = new Vector2(nx, ny);
        
        foreach (var valley in valleys)
        {
            for (int i = 0; i < valley.Length - 1; i++)
            {
                float dist = DistToSegment(pos, valley[i], valley[i + 1]) * WORLD_SIZE;
                
                if (dist < valleyWidth)
                {
                    float influence = 1f - (dist / valleyWidth);
                    influence = influence * influence;
                    minInfluence = Mathf.Max(minInfluence, influence);
                }
            }
        }
        
        if (minInfluence > 0)
        {
            // Carve valley
            float valleyFloor = Mathf.Max(0.02f, currentHeight * 0.4f);
            return Mathf.Lerp(currentHeight, valleyFloor, minInfluence * 0.7f);
        }
        
        return currentHeight;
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
    
    Vector2 RandomOffset()
    {
        return new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
    }
    
    float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
        return Vector2.Distance(p, a + ab * t);
    }
    
    float EdgeDistance(float nx, float ny)
    {
        float dx = Mathf.Min(nx, 1f - nx);
        float dy = Mathf.Min(ny, 1f - ny);
        return Mathf.Min(dx, dy);
    }
    
    [ContextMenu("Randomize")]
    public void Randomize()
    {
        seed = Random.Range(0, 100000);
        GenerateWorld();
    }
}
