using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Procedural medieval town generator using modular kit pieces.
/// Generates villages with Poisson disc sampling for natural placement.
/// </summary>
public class TownGenerator : MonoBehaviour
{
    [Header("Town Layout")]
    public float townRadius = 50f;           // Radius of town area
    public float buildingSpacing = 12f;      // Minimum distance between buildings
    [Range(0.1f, 1f)]
    public float density = 0.7f;             // Building density (0.1 = sparse, 1 = packed)
    public int maxBuildings = 30;            // Maximum buildings to generate
    public int seed = 0;                     // 0 = random seed
    public Vector3 spawnOffset = Vector3.zero;
    
    [Header("Building Settings")]
    [Range(1, 4)]
    public int minFloors = 1;
    [Range(1, 4)]
    public int maxFloors = 2;
    public float floorHeight = 3f;
    public float wallLength = 4f;
    [Range(0f, 1f)]
    public float largeHouseChance = 0.3f;    // Chance for 2x2 buildings
    
    [Header("Town Features")]
    public bool generateTownCenter = true;   // Well/fountain in center
    public bool generatePaths = true;        // Paths between buildings
    [Range(0f, 1f)]
    public float propDensity = 0.5f;         // Crates, barrels, etc.
    
    [Header("Terrain Mapping")]
    public LayerMask terrainLayer = -1;      // Which layers to raycast for ground (-1 = all)
    [Range(5f, 45f)]
    public float maxSlope = 25f;             // Max terrain slope for building placement
    public float terrainOffset = 0.05f;      // Small offset above terrain to prevent z-fighting
    
    [Header("Prefab References - Walls")]
    public GameObject[] wallPrefabs;
    public GameObject[] wallDoorPrefabs;
    public GameObject[] wallWindowPrefabs;
    
    [Header("Prefab References - Structure")]
    public GameObject[] cornerPrefabs;
    public GameObject[] floorPrefabs;
    public GameObject[] roofPrefabs;
    public GameObject[] roofFrontPrefabs;
    
    [Header("Prefab References - Details")]
    public GameObject[] propPrefabs;
    public GameObject[] chimneyPrefabs;
    public GameObject[] balconyPrefabs;
    public GameObject[] fencePrefabs;
    
    [Header("Prefab References - Town")]
    public GameObject townCenterPrefab;      // Well, fountain, etc.
    public GameObject pathPrefab;            // Road/path tile
    
    private Transform townParent;
    private System.Random rng;
    private List<Vector3> buildingPositions = new List<Vector3>();
    
    /// <summary>
    /// Prefab collection for BuildingAssembler
    /// </summary>
    [System.Serializable]
    public struct PrefabSet
    {
        public GameObject[] wallPrefabs;
        public GameObject[] wallDoorPrefabs;
        public GameObject[] wallWindowPrefabs;
        public GameObject[] cornerPrefabs;
        public GameObject[] floorPrefabs;
        public GameObject[] roofPrefabs;
        public GameObject[] roofFrontPrefabs;
        public GameObject[] propPrefabs;
        public GameObject[] chimneyPrefabs;
        public GameObject[] balconyPrefabs;
    }
    
    public PrefabSet GetPrefabSet()
    {
        return new PrefabSet
        {
            wallPrefabs = wallPrefabs,
            wallDoorPrefabs = wallDoorPrefabs,
            wallWindowPrefabs = wallWindowPrefabs,
            cornerPrefabs = cornerPrefabs,
            floorPrefabs = floorPrefabs,
            roofPrefabs = roofPrefabs,
            roofFrontPrefabs = roofFrontPrefabs,
            propPrefabs = propPrefabs,
            chimneyPrefabs = chimneyPrefabs,
            balconyPrefabs = balconyPrefabs
        };
    }
    
    [ContextMenu("Generate Town")]
    public void GenerateTown()
    {
        // Initialize RNG
        if (seed == 0) seed = Random.Range(1, 99999);
        rng = new System.Random(seed);
        
        // Clear existing
        ClearTown();
        
        townParent = new GameObject($"Town_Seed{seed}").transform;
        townParent.SetParent(transform);
        townParent.localPosition = spawnOffset;
        
        buildingPositions.Clear();
        
        // Generate building positions using Poisson disc sampling
        List<Vector3> positions = GenerateBuildingPositions();
        
        // Place town center
        if (generateTownCenter && townCenterPrefab != null)
        {
            PlacePiece(townCenterPrefab, townParent, Vector3.zero, Quaternion.identity);
        }
        
        // Generate buildings
        foreach (Vector3 pos in positions)
        {
            float distFromCenter = pos.magnitude;
            
            // Buildings near center are more likely to be larger/important
            bool isLarge = distFromCenter < townRadius * 0.3f && rng.NextDouble() < largeHouseChance * 1.5f 
                        || rng.NextDouble() < largeHouseChance;
            
            int floors = rng.Next(minFloors, maxFloors + 1);
            
            // Taller buildings near center
            if (distFromCenter < townRadius * 0.3f && rng.NextDouble() < 0.5f)
                floors = Mathf.Min(floors + 1, maxFloors);
            
            GenerateBuilding(pos, isLarge ? 2 : 1, isLarge ? 2 : 1, floors);
            buildingPositions.Add(pos);
        }
        
        // Generate paths
        if (generatePaths && pathPrefab != null)
        {
            GeneratePaths();
        }
        
        // Scatter props
        if (propPrefabs.Length > 0 && propDensity > 0)
        {
            ScatterProps();
        }
        
        Debug.Log($"[TownGenerator] Generated town with {positions.Count} buildings, seed {seed}");
    }
    
    List<Vector3> GenerateBuildingPositions()
    {
        List<Vector3> positions = new List<Vector3>();
        List<Vector3> activeList = new List<Vector3>();
        
        // Adjust spacing based on density
        float spacing = buildingSpacing / density;
        int attempts = 30;
        
        // Start with a point near center (but not at center for town square)
        Vector2 startOffset = Random.insideUnitCircle.normalized * (buildingSpacing * 1.5f);
        Vector3 startPoint = new Vector3(startOffset.x, 0, startOffset.y);
        positions.Add(startPoint);
        activeList.Add(startPoint);
        
        while (activeList.Count > 0 && positions.Count < maxBuildings)
        {
            // Pick random point from active list
            int idx = rng.Next(activeList.Count);
            Vector3 point = activeList[idx];
            
            bool foundValid = false;
            
            for (int i = 0; i < attempts; i++)
            {
                // Generate random point in annulus around current point
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = spacing + (float)rng.NextDouble() * spacing;
                
                Vector3 candidate = point + new Vector3(
                    Mathf.Cos(angle) * dist,
                    0,
                    Mathf.Sin(angle) * dist
                );
                
                // Check bounds
                if (candidate.magnitude > townRadius) continue;
                
                // Check distance from center (leave space for town square)
                if (generateTownCenter && candidate.magnitude < buildingSpacing) continue;
                
                // Check distance from other buildings
                bool valid = true;
                foreach (Vector3 existing in positions)
                {
                    if (Vector3.Distance(candidate, existing) < spacing)
                    {
                        valid = false;
                        break;
                    }
                }
                
                if (valid && IsValidBuildingSite(candidate))
                {
                    positions.Add(candidate);
                    activeList.Add(candidate);
                    foundValid = true;
                    break;
                }
            }
            
            if (!foundValid)
            {
                activeList.RemoveAt(idx);
            }
        }
        
        return positions;
    }
    
    bool IsValidBuildingSite(Vector3 localPos)
    {
        Vector3 worldPos = townParent.TransformPoint(localPos) + Vector3.up * 100f;
        
        // Raycast down to check terrain
        if (Physics.Raycast(worldPos, Vector3.down, out RaycastHit hit, 200f, terrainLayer))
        {
            // Check slope
            float slope = Vector3.Angle(hit.normal, Vector3.up);
            if (slope > maxSlope) return false;
            
            // Check if in water (by tag or layer)
            if (hit.collider.CompareTag("Water")) return false;
            
            return true;
        }
        
        // No terrain found = invalid
        return false;
    }
    
    /// <summary>
    /// Snaps a position to the terrain below it
    /// </summary>
    Vector3 SnapToTerrain(Vector3 worldPos)
    {
        Vector3 rayStart = worldPos + Vector3.up * 100f;
        
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 200f, terrainLayer))
        {
            return hit.point + Vector3.up * terrainOffset;
        }
        
        return worldPos;
    }
    
    void GenerateBuilding(Vector3 position, int widthUnits, int depthUnits, int floors)
    {
        GameObject building = new GameObject("Building");
        building.transform.SetParent(townParent);
        building.transform.localPosition = position;
        
        // Snap to terrain
        Vector3 snappedPos = SnapToTerrain(building.transform.position);
        building.transform.position = snappedPos;
        
        float width = widthUnits * wallLength;
        float depth = depthUnits * wallLength;
        
        // Generate each floor
        for (int floor = 0; floor < floors; floor++)
        {
            float floorY = floor * floorHeight;
            GenerateFloorWalls(building.transform, width, depth, floorY, floor == 0);
        }
        
        // Add roof
        GenerateRoof(building.transform, width, depth, floors * floorHeight);
        
        // Add chimney
        if (chimneyPrefabs.Length > 0 && rng.NextDouble() < 0.6f)
        {
            GameObject chimney = chimneyPrefabs[rng.Next(chimneyPrefabs.Length)];
            float chimneyX = (float)(rng.NextDouble() - 0.5) * width * 0.5f;
            float chimneyZ = (float)(rng.NextDouble() - 0.5) * depth * 0.5f;
            PlacePiece(chimney, building.transform, 
                new Vector3(chimneyX, floors * floorHeight + 1f, chimneyZ), 
                Quaternion.identity);
        }
        
        // Random rotation (face toward center or random)
        Vector3 toCenter = -position.normalized;
        float baseAngle = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
        float snappedAngle = Mathf.Round(baseAngle / 90f) * 90f;
        
        // 70% face center, 30% random
        if (rng.NextDouble() < 0.3f)
            snappedAngle = rng.Next(4) * 90f;
        
        building.transform.rotation = Quaternion.Euler(0, snappedAngle, 0);
    }
    
    void GenerateFloorWalls(Transform parent, float width, float depth, float y, bool isGroundFloor)
    {
        int wallsX = Mathf.Max(1, Mathf.RoundToInt(width / wallLength));
        int wallsZ = Mathf.Max(1, Mathf.RoundToInt(depth / wallLength));
        
        // Front wall (with door on ground floor)
        for (int i = 0; i < wallsX; i++)
        {
            Vector3 pos = new Vector3(
                -width/2 + wallLength/2 + i * wallLength,
                y,
                -depth/2
            );
            
            GameObject wallPrefab;
            if (isGroundFloor && i == wallsX / 2 && wallDoorPrefabs.Length > 0)
            {
                wallPrefab = wallDoorPrefabs[rng.Next(wallDoorPrefabs.Length)];
            }
            else if (!isGroundFloor && wallWindowPrefabs.Length > 0 && rng.NextDouble() < 0.6f)
            {
                wallPrefab = wallWindowPrefabs[rng.Next(wallWindowPrefabs.Length)];
            }
            else if (wallPrefabs.Length > 0)
            {
                wallPrefab = wallPrefabs[rng.Next(wallPrefabs.Length)];
            }
            else continue;
            
            PlacePiece(wallPrefab, parent, pos, Quaternion.identity);
        }
        
        // Back wall
        for (int i = 0; i < wallsX; i++)
        {
            Vector3 pos = new Vector3(
                -width/2 + wallLength/2 + i * wallLength,
                y,
                depth/2
            );
            
            GameObject wallPrefab = GetRandomWallOrWindow(isGroundFloor);
            if (wallPrefab != null)
                PlacePiece(wallPrefab, parent, pos, Quaternion.Euler(0, 180, 0));
        }
        
        // Left wall
        for (int i = 0; i < wallsZ; i++)
        {
            Vector3 pos = new Vector3(
                -width/2,
                y,
                -depth/2 + wallLength/2 + i * wallLength
            );
            
            GameObject wallPrefab = GetRandomWallOrWindow(isGroundFloor);
            if (wallPrefab != null)
                PlacePiece(wallPrefab, parent, pos, Quaternion.Euler(0, -90, 0));
        }
        
        // Right wall
        for (int i = 0; i < wallsZ; i++)
        {
            Vector3 pos = new Vector3(
                width/2,
                y,
                -depth/2 + wallLength/2 + i * wallLength
            );
            
            GameObject wallPrefab = GetRandomWallOrWindow(isGroundFloor);
            if (wallPrefab != null)
                PlacePiece(wallPrefab, parent, pos, Quaternion.Euler(0, 90, 0));
        }
        
        // Corners
        if (cornerPrefabs.Length > 0)
        {
            GameObject corner = cornerPrefabs[rng.Next(cornerPrefabs.Length)];
            PlacePiece(corner, parent, new Vector3(-width/2, y, -depth/2), Quaternion.identity);
            PlacePiece(corner, parent, new Vector3(width/2, y, -depth/2), Quaternion.Euler(0, 90, 0));
            PlacePiece(corner, parent, new Vector3(width/2, y, depth/2), Quaternion.Euler(0, 180, 0));
            PlacePiece(corner, parent, new Vector3(-width/2, y, depth/2), Quaternion.Euler(0, -90, 0));
        }
        
        // Floor
        if (floorPrefabs.Length > 0)
        {
            GameObject floor = floorPrefabs[rng.Next(floorPrefabs.Length)];
            PlacePiece(floor, parent, new Vector3(0, y, 0), Quaternion.identity);
        }
    }
    
    GameObject GetRandomWallOrWindow(bool isGroundFloor)
    {
        if (isGroundFloor)
        {
            return wallPrefabs.Length > 0 ? wallPrefabs[rng.Next(wallPrefabs.Length)] : null;
        }
        else
        {
            if (wallWindowPrefabs.Length > 0 && rng.NextDouble() < 0.5f)
                return wallWindowPrefabs[rng.Next(wallWindowPrefabs.Length)];
            return wallPrefabs.Length > 0 ? wallPrefabs[rng.Next(wallPrefabs.Length)] : null;
        }
    }
    
    void GenerateRoof(Transform parent, float width, float depth, float y)
    {
        if (roofPrefabs.Length == 0) return;
        
        GameObject roof = roofPrefabs[rng.Next(roofPrefabs.Length)];
        PlacePiece(roof, parent, new Vector3(0, y, 0), Quaternion.identity);
        
        if (roofFrontPrefabs.Length > 0 && rng.NextDouble() < 0.7f)
        {
            GameObject front = roofFrontPrefabs[rng.Next(roofFrontPrefabs.Length)];
            PlacePiece(front, parent, new Vector3(0, y, -depth/2), Quaternion.identity);
            PlacePiece(front, parent, new Vector3(0, y, depth/2), Quaternion.Euler(0, 180, 0));
        }
    }
    
    void GeneratePaths()
    {
        // Connect buildings to center
        foreach (Vector3 pos in buildingPositions)
        {
            int segments = Mathf.CeilToInt(pos.magnitude / 3f);
            
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 pathPoint = Vector3.Lerp(pos, Vector3.zero, t);
                
                // Add some noise to path
                if (i > 0 && i < segments)
                {
                    pathPoint += new Vector3(
                        (float)(rng.NextDouble() - 0.5) * 1f,
                        0,
                        (float)(rng.NextDouble() - 0.5) * 1f
                    );
                }
                
                // Snap to terrain
                Vector3 worldPathPos = townParent.TransformPoint(pathPoint);
                Vector3 snappedPath = SnapToTerrain(worldPathPos);
                pathPoint = townParent.InverseTransformPoint(snappedPath);
                
                PlacePiece(pathPrefab, townParent, pathPoint, 
                    Quaternion.Euler(0, rng.Next(4) * 90f, 0));
            }
        }
    }
    
    void ScatterProps()
    {
        int propCount = Mathf.RoundToInt(buildingPositions.Count * propDensity * 3f);
        
        for (int i = 0; i < propCount; i++)
        {
            // Random position near buildings
            Vector3 basePos = buildingPositions[rng.Next(buildingPositions.Count)];
            Vector2 offset = Random.insideUnitCircle * 5f;
            Vector3 propPos = basePos + new Vector3(offset.x, 0, offset.y);
            
            // Check not too close to building centers
            bool valid = true;
            foreach (Vector3 bPos in buildingPositions)
            {
                if (Vector3.Distance(propPos, bPos) < 3f)
                {
                    valid = false;
                    break;
                }
            }
            
            if (valid && propPos.magnitude < townRadius)
            {
                GameObject prop = propPrefabs[rng.Next(propPrefabs.Length)];
                
                // Snap to terrain using world position
                Vector3 worldPropPos = townParent.TransformPoint(propPos);
                Vector3 snappedPos = SnapToTerrain(worldPropPos);
                propPos = townParent.InverseTransformPoint(snappedPos);
                
                PlacePiece(prop, townParent, propPos, 
                    Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0));
            }
        }
    }
    
    void PlacePiece(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot)
    {
        if (prefab == null) return;
        
        GameObject piece = Instantiate(prefab, parent);
        piece.transform.localPosition = localPos;
        piece.transform.localRotation = localRot;
    }
    
    [ContextMenu("Clear Town")]
    public void ClearTown()
    {
        if (townParent != null)
            DestroyImmediate(townParent.gameObject);
        buildingPositions.Clear();
    }
    
    [ContextMenu("Regenerate (New Seed)")]
    public void RegenerateNewSeed()
    {
        seed = 0;
        GenerateTown();
    }
    
    // Gizmos for editor visualization
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + spawnOffset, townRadius);
        
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + spawnOffset, buildingSpacing);
        
        // Draw building positions if generated
        Gizmos.color = Color.cyan;
        foreach (Vector3 pos in buildingPositions)
        {
            Gizmos.DrawWireCube(transform.position + spawnOffset + pos, Vector3.one * 3f);
        }
    }
}
