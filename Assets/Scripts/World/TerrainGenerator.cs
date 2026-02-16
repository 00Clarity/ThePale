using UnityEngine;

/// <summary>
/// Procedural terrain generator using layered noise.
/// Creates gameplay-friendly terrain with flat areas, valleys, and mountains.
/// </summary>
public class TerrainGenerator : MonoBehaviour
{
    [Header("Terrain Size")]
    [Tooltip("Width and length of terrain in units")]
    public int terrainSize = 513;
    
    [Tooltip("Maximum height of terrain")]
    public float terrainHeight = 80f;
    
    [Header("Base Terrain (Large Features)")]
    [Tooltip("Scale of major landforms")]
    public float baseScale = 200f;
    
    [Tooltip("How flat vs mountainous (0=flat, 1=mountains everywhere)")]
    [Range(0f, 1f)]
    public float mountainousness = 0.3f;
    
    [Header("Detail Noise")]
    [Tooltip("Scale of small details")]
    public float detailScale = 50f;
    
    [Tooltip("Strength of detail noise")]
    [Range(0f, 0.5f)]
    public float detailStrength = 0.15f;
    
    [Header("Valleys & Paths")]
    [Tooltip("Create natural valleys/paths through terrain")]
    public bool generateValleys = true;
    
    [Tooltip("How many valley paths to carve")]
    [Range(0, 10)]
    public int valleyCount = 3;
    
    [Tooltip("How wide valleys are")]
    public float valleyWidth = 30f;
    
    [Header("Flatness")]
    [Tooltip("Flatten areas below this threshold (0-1)")]
    [Range(0f, 0.5f)]
    public float flattenThreshold = 0.25f;
    
    [Tooltip("How aggressively to flatten low areas")]
    [Range(0f, 1f)]
    public float flattenStrength = 0.7f;
    
    [Header("Mountains")]
    [Tooltip("Only allow mountains above this height threshold")]
    [Range(0.5f, 0.9f)]
    public float mountainThreshold = 0.6f;
    
    [Tooltip("How sharply mountains rise")]
    [Range(1f, 4f)]
    public float mountainSharpness = 2f;
    
    [Header("Random")]
    public int seed = 42;
    public Vector2 offset;
    
    [Header("References")]
    public Terrain terrain;
    
    private void Start()
    {
        if (terrain == null)
        {
            terrain = GetComponent<Terrain>();
        }
        
        if (terrain != null)
        {
            GenerateTerrain();
        }
    }
    
    [ContextMenu("Generate Terrain")]
    public void GenerateTerrain()
    {
        if (terrain == null)
        {
            Debug.LogError("No terrain assigned!");
            return;
        }
        
        TerrainData terrainData = terrain.terrainData;
        
        // Set terrain size
        terrainData.heightmapResolution = terrainSize;
        terrainData.size = new Vector3(terrainSize, terrainHeight, terrainSize);
        
        // Generate and apply heightmap
        float[,] heights = GenerateHeights();
        terrainData.SetHeights(0, 0, heights);
        
        Debug.Log($"[TerrainGenerator] Generated {terrainSize}x{terrainSize} terrain with seed {seed}");
    }
    
    float[,] GenerateHeights()
    {
        float[,] heights = new float[terrainSize, terrainSize];
        
        System.Random prng = new System.Random(seed);
        
        // Generate offsets for different noise layers
        Vector2 baseOffset = new Vector2(prng.Next(-100000, 100000), prng.Next(-100000, 100000)) + offset;
        Vector2 detailOffset = new Vector2(prng.Next(-100000, 100000), prng.Next(-100000, 100000));
        Vector2 mountainOffset = new Vector2(prng.Next(-100000, 100000), prng.Next(-100000, 100000));
        
        // Generate valley paths
        Vector2[][] valleyPaths = null;
        if (generateValleys && valleyCount > 0)
        {
            valleyPaths = GenerateValleyPaths(prng);
        }
        
        float halfSize = terrainSize / 2f;
        
        for (int y = 0; y < terrainSize; y++)
        {
            for (int x = 0; x < terrainSize; x++)
            {
                // === Layer 1: Base terrain (large gentle features) ===
                float baseNoise = SampleNoise(x, y, baseOffset, baseScale, halfSize);
                baseNoise = (baseNoise + 1f) / 2f; // Normalize to 0-1
                
                // === Layer 2: Mountain mask (where mountains CAN appear) ===
                float mountainMask = SampleNoise(x, y, mountainOffset, baseScale * 1.5f, halfSize);
                mountainMask = (mountainMask + 1f) / 2f;
                
                // === Layer 3: Detail noise ===
                float detail = SampleNoise(x, y, detailOffset, detailScale, halfSize);
                detail = detail * detailStrength;
                
                // === Combine layers ===
                float height = baseNoise;
                
                // Flatten low areas (create plains)
                if (height < flattenThreshold)
                {
                    float flattenAmount = 1f - (height / flattenThreshold);
                    height = Mathf.Lerp(height, height * (1f - flattenStrength), flattenAmount);
                }
                
                // Mountains only where mask allows AND base terrain is high
                if (mountainMask > mountainThreshold && height > 0.4f)
                {
                    float mountainInfluence = (mountainMask - mountainThreshold) / (1f - mountainThreshold);
                    mountainInfluence *= mountainousness;
                    height = height + Mathf.Pow(mountainInfluence, mountainSharpness) * 0.5f;
                }
                
                // Add detail
                height += detail;
                
                // === Apply valley carving ===
                if (valleyPaths != null)
                {
                    float valleyDepression = GetValleyInfluence(x, y, valleyPaths);
                    height = Mathf.Lerp(height, height * 0.3f, valleyDepression);
                }
                
                // Clamp final height
                heights[x, y] = Mathf.Clamp01(height);
            }
        }
        
        return heights;
    }
    
    float SampleNoise(int x, int y, Vector2 offset, float scale, float halfSize)
    {
        float sampleX = (x - halfSize + offset.x) / scale;
        float sampleY = (y - halfSize + offset.y) / scale;
        
        // Multi-octave noise for natural look
        float noise = 0f;
        float amplitude = 1f;
        float frequency = 1f;
        float maxValue = 0f;
        
        for (int i = 0; i < 4; i++)
        {
            noise += Mathf.PerlinNoise(sampleX * frequency, sampleY * frequency) * amplitude;
            maxValue += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        
        return (noise / maxValue) * 2f - 1f; // Return -1 to 1
    }
    
    Vector2[][] GenerateValleyPaths(System.Random prng)
    {
        Vector2[][] paths = new Vector2[valleyCount][];
        
        for (int v = 0; v < valleyCount; v++)
        {
            // Start from random edge
            Vector2 start, end;
            int edge = prng.Next(4);
            
            switch (edge)
            {
                case 0: // Top to bottom
                    start = new Vector2(prng.Next(terrainSize), 0);
                    end = new Vector2(prng.Next(terrainSize), terrainSize - 1);
                    break;
                case 1: // Left to right
                    start = new Vector2(0, prng.Next(terrainSize));
                    end = new Vector2(terrainSize - 1, prng.Next(terrainSize));
                    break;
                case 2: // Diagonal
                    start = new Vector2(prng.Next(terrainSize / 2), prng.Next(terrainSize / 2));
                    end = new Vector2(terrainSize / 2 + prng.Next(terrainSize / 2), terrainSize / 2 + prng.Next(terrainSize / 2));
                    break;
                default: // Center outward
                    start = new Vector2(terrainSize / 2 + prng.Next(-100, 100), terrainSize / 2 + prng.Next(-100, 100));
                    end = new Vector2(prng.Next(terrainSize), prng.Next(terrainSize));
                    break;
            }
            
            // Generate winding path with control points
            int segments = 10;
            paths[v] = new Vector2[segments];
            
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector2 basePoint = Vector2.Lerp(start, end, t);
                
                // Add wandering
                float wander = Mathf.Sin(t * Mathf.PI * 2f + v) * terrainSize * 0.1f;
                basePoint.x += wander;
                basePoint.y += Mathf.Cos(t * Mathf.PI * 3f + v) * terrainSize * 0.05f;
                
                paths[v][i] = basePoint;
            }
        }
        
        return paths;
    }
    
    float GetValleyInfluence(int x, int y, Vector2[][] paths)
    {
        float maxInfluence = 0f;
        Vector2 point = new Vector2(x, y);
        
        foreach (var path in paths)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                // Distance to line segment
                float dist = DistanceToLineSegment(point, path[i], path[i + 1]);
                
                // Convert distance to influence (closer = more influence)
                float influence = 1f - Mathf.Clamp01(dist / valleyWidth);
                influence = Mathf.Pow(influence, 2f); // Smooth falloff
                
                maxInfluence = Mathf.Max(maxInfluence, influence);
            }
        }
        
        return maxInfluence;
    }
    
    float DistanceToLineSegment(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
    {
        Vector2 line = lineEnd - lineStart;
        float len = line.magnitude;
        line.Normalize();
        
        Vector2 toPoint = point - lineStart;
        float projection = Vector2.Dot(toPoint, line);
        projection = Mathf.Clamp(projection, 0, len);
        
        Vector2 closest = lineStart + line * projection;
        return Vector2.Distance(point, closest);
    }
    
    [ContextMenu("Randomize Seed")]
    public void RandomizeSeed()
    {
        seed = Random.Range(0, 100000);
        GenerateTerrain();
    }
}
