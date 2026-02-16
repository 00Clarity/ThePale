using UnityEngine;
using System;

/// <summary>
/// Master controller for procedural world generation.
/// Coordinates terrain, biomes, structures, and spawns.
/// </summary>
public class WorldGenerator : MonoBehaviour
{
    [Header("World Settings")]
    [Tooltip("World seed - same seed = same world")]
    public int worldSeed = -1; // -1 = random
    
    /// <summary>
    /// World size is fixed at 3200m x 3200m (~10 sq km) to match Morrowind scale
    /// </summary>
    public const int WORLD_SIZE = 3200;
    public int worldSize => WORLD_SIZE;
    
    [Tooltip("Generate on Awake?")]
    public bool generateOnStart = true;
    
    [Header("Generation Phases")]
    public bool generateTerrain = true;
    public bool generateBiomes = true;
    public bool generateStructures = true;
    public bool generateSpawnPoints = true;
    
    [Header("References")]
    public Terrain terrain;
    public TerrainGenerator terrainGenerator;
    
    [Header("Debug")]
    public bool logProgress = true;
    
    // Events for other systems to hook into
    public static event Action<int> OnWorldGenerationStarted;
    public static event Action<int> OnWorldGenerationComplete;
    public static event Action<Vector3> OnPlayerSpawnPointReady;
    
    // World state
    public int CurrentSeed { get; private set; }
    public bool IsGenerated { get; private set; }
    public Vector3 PlayerSpawnPoint { get; private set; }
    
    private System.Random worldRandom;
    
    private void Awake()
    {
        // Auto-find references if not assigned
        if (terrain == null)
            terrain = FindFirstObjectByType<Terrain>();
        
        if (terrainGenerator == null && terrain != null)
            terrainGenerator = terrain.GetComponent<TerrainGenerator>();
    }
    
    private void Start()
    {
        if (generateOnStart)
        {
            GenerateWorld();
        }
    }
    
    /// <summary>
    /// Generate a complete world. Call this to create a new world.
    /// </summary>
    /// <param name="seed">Specific seed, or -1 for random</param>
    public void GenerateWorld(int seed = -1)
    {
        // Determine seed
        if (seed == -1)
        {
            seed = worldSeed == -1 
                ? UnityEngine.Random.Range(0, int.MaxValue) 
                : worldSeed;
        }
        
        CurrentSeed = seed;
        worldRandom = new System.Random(seed);
        
        Log($"=== WORLD GENERATION STARTED ===");
        Log($"Seed: {CurrentSeed}");
        Log($"Size: {worldSize}x{worldSize} units");
        
        OnWorldGenerationStarted?.Invoke(CurrentSeed);
        
        float startTime = Time.realtimeSinceStartup;
        
        // Phase 1: Terrain
        if (generateTerrain)
        {
            GenerateTerrainPhase();
        }
        
        // Phase 2: Biomes
        if (generateBiomes)
        {
            GenerateBiomesPhase();
        }
        
        // Phase 3: Structures
        if (generateStructures)
        {
            GenerateStructuresPhase();
        }
        
        // Phase 4: Spawn Points
        if (generateSpawnPoints)
        {
            GenerateSpawnPointsPhase();
        }
        
        float elapsed = Time.realtimeSinceStartup - startTime;
        
        IsGenerated = true;
        
        Log($"=== WORLD GENERATION COMPLETE ===");
        Log($"Time: {elapsed:F2}s");
        Log($"Player spawn: {PlayerSpawnPoint}");
        
        OnWorldGenerationComplete?.Invoke(CurrentSeed);
        OnPlayerSpawnPointReady?.Invoke(PlayerSpawnPoint);
    }
    
    private void GenerateTerrainPhase()
    {
        Log("Phase 1: Generating terrain...");
        
        if (terrainGenerator == null)
        {
            Debug.LogError("[WorldGenerator] No TerrainGenerator found!");
            return;
        }
        
        // Configure terrain generator with our seed
        terrainGenerator.seed = CurrentSeed;
        terrainGenerator.terrainSize = GetTerrainResolution();
        
        // Set terrain data size
        if (terrain != null && terrain.terrainData != null)
        {
            terrain.terrainData.size = new Vector3(worldSize, terrainGenerator.terrainHeight, worldSize);
        }
        
        // Generate!
        terrainGenerator.GenerateTerrain();
        
        Log("Phase 1: Terrain complete");
    }
    
    private void GenerateBiomesPhase()
    {
        Log("Phase 2: Generating biomes...");
        
        // TODO: Implement biome generation
        // - Use Voronoi or cellular noise to divide terrain into regions
        // - Assign biome types based on position, height, moisture
        // - Paint terrain textures accordingly
        
        Log("Phase 2: Biomes complete (placeholder)");
    }
    
    private void GenerateStructuresPhase()
    {
        Log("Phase 3: Generating structures...");
        
        // TODO: Implement structure generation
        // - Identify valid placement locations (flat areas, biome-appropriate)
        // - Place settlements, ruins, caves, dungeons
        // - Use our 104 Blender assets
        
        Log("Phase 3: Structures complete (placeholder)");
    }
    
    private void GenerateSpawnPointsPhase()
    {
        Log("Phase 4: Generating spawn points...");
        
        // Find a valid player spawn point
        PlayerSpawnPoint = FindValidSpawnPoint();
        
        // TODO: Generate enemy spawn points, loot locations, etc.
        
        Log("Phase 4: Spawn points complete");
    }
    
    private Vector3 FindValidSpawnPoint()
    {
        // Try to find a relatively flat area near the center
        int attempts = 100;
        float centerX = worldSize / 2f;
        float centerZ = worldSize / 2f;
        float searchRadius = worldSize / 4f;
        
        for (int i = 0; i < attempts; i++)
        {
            float x = centerX + (float)(worldRandom.NextDouble() * 2 - 1) * searchRadius;
            float z = centerZ + (float)(worldRandom.NextDouble() * 2 - 1) * searchRadius;
            
            // Sample terrain height
            float y = terrain.SampleHeight(new Vector3(x, 0, z));
            
            // Check if it's not too steep (sample nearby points)
            float y1 = terrain.SampleHeight(new Vector3(x + 2, 0, z));
            float y2 = terrain.SampleHeight(new Vector3(x, 0, z + 2));
            
            float slope = Mathf.Max(Mathf.Abs(y - y1), Mathf.Abs(y - y2));
            
            // Accept if slope is gentle enough
            if (slope < 2f)
            {
                return new Vector3(x, y + 1f, z); // +1 to be above ground
            }
        }
        
        // Fallback: just use center
        float fallbackY = terrain.SampleHeight(new Vector3(centerX, 0, centerZ));
        return new Vector3(centerX, fallbackY + 1f, centerZ);
    }
    
    private int GetTerrainResolution()
    {
        // Fixed at 2049 for 10 sq km world
        // This gives ~1.56m per heightmap sample - good detail
        return 2049;
    }
    
    private void Log(string message)
    {
        if (logProgress)
        {
            Debug.Log($"[WorldGenerator] {message}");
        }
    }
    
    /// <summary>
    /// Regenerate the world with a new random seed
    /// </summary>
    [ContextMenu("Generate New World")]
    public void GenerateNewWorld()
    {
        GenerateWorld(-1);
    }
    
    /// <summary>
    /// Regenerate with the same seed (for testing)
    /// </summary>
    [ContextMenu("Regenerate Same World")]
    public void RegenerateSameWorld()
    {
        GenerateWorld(CurrentSeed);
    }
}
