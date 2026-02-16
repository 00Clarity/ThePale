using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Simple town generator for pre-built building prefabs.
/// Uses Poisson disc sampling for natural placement.
/// Designed for Medieval Town Exteriors and similar asset packs.
/// </summary>
public class SimpleTownGenerator : MonoBehaviour
{
    [Header("Town Layout")]
    public float townRadius = 80f;
    public float buildingSpacing = 12f;
    [Range(0.1f, 1f)]
    public float density = 0.7f;
    public int maxBuildings = 25;
    public int seed = 0;
    
    [Header("Street Layout")]
    [Range(2, 6)]
    public int numStreets = 4;
    public float streetWidth = 8f;
    [Range(0f, 1f)]
    public float streetCurve = 0.3f;
    
    [Header("Terrain")]
    public LayerMask terrainLayer = -1;
    [Range(5f, 45f)]
    public float maxSlope = 30f;
    public float terrainOffset = 0.1f;
    
    [Header("Building Prefabs")]
    public GameObject[] buildingPrefabs;
    [Tooltip("Y rotation offset to fix facing direction (try 90, -90, or 180)")]
    public float buildingRotationOffset = -90f;
    [Tooltip("X rotation offset to fix tipped over buildings (try -90 or 90)")]
    public float buildingTiltOffset = -90f;
    
    [Header("Town Center")]
    public GameObject townCenterPrefab;
    public float centerRadius = 8f;
    
    [Header("Props & Decoration")]
    public GameObject[] propPrefabs;
    [Range(0f, 1f)]
    public float propDensity = 0.5f;
    public float propSpacing = 3f;
    
    [Header("Fences")]
    public GameObject[] fencePrefabs;
    public bool generateFences = true;
    [Range(0f, 1f)]
    public float fenceChance = 0.3f;
    
    [Header("Lighting")]
    public GameObject lanternPrefab;
    [Range(0f, 1f)]
    public float lanternChance = 0.4f;
    
    private Transform townParent;
    private System.Random rng;
    private List<Vector3> buildingPositions = new List<Vector3>();
    
    [ContextMenu("Generate Town")]
    public void GenerateTown()
    {
        if (buildingPrefabs == null || buildingPrefabs.Length == 0)
        {
            Debug.LogError("[SimpleTownGenerator] No building prefabs assigned!");
            return;
        }
        
        // Initialize
        if (seed == 0) seed = Random.Range(1, 99999);
        rng = new System.Random(seed);
        
        ClearTown();
        
        townParent = new GameObject($"Town_Seed{seed}").transform;
        townParent.SetParent(transform);
        townParent.localPosition = Vector3.zero;
        
        buildingPositions.Clear();
        
        // Generate building positions first
        List<Vector3> positions = GenerateBuildingPositions();
        
        // Place buildings BEFORE town center (so raycasts don't hit well collider)
        foreach (Vector3 pos in positions)
        {
            PlaceBuilding(pos);
        }
        
        // Place town center (well, fountain, etc.) AFTER buildings
        if (townCenterPrefab != null)
        {
            Vector3 centerPos = SnapToTerrain(transform.position);
            // Apply same rotation fix as buildings
            Quaternion centerRotation = Quaternion.Euler(buildingTiltOffset, 0, 0);
            GameObject center = Instantiate(townCenterPrefab, centerPos, centerRotation, townParent);
            center.name = "TownCenter";
            
            // Align well to terrain too
            AlignToTerrain(center);
        }
        
        // Scatter props
        if (propPrefabs != null && propPrefabs.Length > 0 && propDensity > 0)
        {
            ScatterProps();
        }
        
        Debug.Log($"[SimpleTownGenerator] Generated town with {buildingPositions.Count} buildings (seed: {seed})");
    }
    
    List<Vector3> GenerateBuildingPositions()
    {
        List<Vector3> positions = new List<Vector3>();
        List<Vector2> streetLines = new List<Vector2>(); // Store street angles
        
        float spacing = buildingSpacing / density;
        
        // Generate streets radiating from center
        float angleStep = 360f / numStreets;
        float startAngle = (float)rng.NextDouble() * angleStep; // Random rotation for variety
        
        for (int s = 0; s < numStreets; s++)
        {
            float streetAngle = startAngle + s * angleStep;
            // Add some randomness to street angles
            streetAngle += ((float)rng.NextDouble() - 0.5f) * angleStep * 0.4f;
            streetLines.Add(new Vector2(streetAngle, streetAngle * Mathf.Deg2Rad));
        }
        
        // Place buildings along each street
        foreach (Vector2 street in streetLines)
        {
            float angleRad = street.y;
            Vector3 streetDir = new Vector3(Mathf.Cos(angleRad), 0, Mathf.Sin(angleRad));
            Vector3 streetPerp = new Vector3(-streetDir.z, 0, streetDir.x);
            
            // Buildings along both sides of street
            float dist = centerRadius + buildingSpacing;
            int buildingsOnStreet = 0;
            int maxPerStreet = maxBuildings / numStreets + 2;
            
            while (dist < townRadius * 0.9f && buildingsOnStreet < maxPerStreet && positions.Count < maxBuildings)
            {
                // Curve the street slightly
                float curveOffset = Mathf.Sin(dist * 0.05f) * streetCurve * 20f;
                Vector3 streetPoint = streetDir * dist + streetPerp * curveOffset;
                
                // Place on both sides of street
                for (int side = -1; side <= 1; side += 2)
                {
                    if (positions.Count >= maxBuildings) break;
                    
                    // Offset from street center
                    float sideOffset = streetWidth * 0.5f + buildingSpacing * 0.5f;
                    sideOffset += (float)rng.NextDouble() * buildingSpacing * 0.5f; // Randomize
                    
                    Vector3 candidate = streetPoint + streetPerp * side * sideOffset;
                    
                    // Add some perpendicular jitter
                    candidate += streetDir * ((float)rng.NextDouble() - 0.5f) * buildingSpacing * 0.3f;
                    
                    if (IsValidPlacement(candidate, positions, spacing * 0.8f))
                    {
                        positions.Add(candidate);
                        buildingsOnStreet++;
                    }
                }
                
                // Move along street
                dist += buildingSpacing * (0.8f + (float)rng.NextDouble() * 0.4f);
            }
        }
        
        // Fill in some clusters between streets
        int clusterAttempts = maxBuildings - positions.Count;
        for (int i = 0; i < clusterAttempts * 3 && positions.Count < maxBuildings; i++)
        {
            // Pick a random angle between streets
            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            float dist = centerRadius + buildingSpacing + (float)rng.NextDouble() * (townRadius * 0.6f - centerRadius);
            
            Vector3 candidate = new Vector3(Mathf.Cos(angle) * dist, 0, Mathf.Sin(angle) * dist);
            
            // Check it's not too close to a street (we want buildings in the gaps)
            bool nearStreet = false;
            foreach (Vector2 street in streetLines)
            {
                float streetAngle = street.y;
                float candAngle = Mathf.Atan2(candidate.z, candidate.x);
                float angleDiff = Mathf.Abs(Mathf.DeltaAngle(streetAngle * Mathf.Rad2Deg, candAngle * Mathf.Rad2Deg));
                if (angleDiff < 20f)
                {
                    nearStreet = true;
                    break;
                }
            }
            
            if (!nearStreet && IsValidPlacement(candidate, positions, spacing))
            {
                positions.Add(candidate);
            }
        }
        
        // Add some buildings around the plaza
        int plazaBuildings = Mathf.Min(numStreets + 2, maxBuildings - positions.Count);
        for (int i = 0; i < plazaBuildings; i++)
        {
            float angle = (float)i / plazaBuildings * Mathf.PI * 2f;
            angle += (float)rng.NextDouble() * 0.3f; // Slight randomness
            
            float dist = centerRadius + buildingSpacing * 0.7f;
            Vector3 candidate = new Vector3(Mathf.Cos(angle) * dist, 0, Mathf.Sin(angle) * dist);
            
            if (IsValidPlacement(candidate, positions, spacing * 0.7f))
            {
                positions.Add(candidate);
            }
        }
        
        return positions;
    }
    
    bool IsValidPlacement(Vector3 candidate, List<Vector3> existing, float minDist)
    {
        // Check bounds
        if (candidate.magnitude > townRadius) return false;
        if (candidate.magnitude < centerRadius * 0.8f) return false;
        
        // Check distance from others
        foreach (Vector3 pos in existing)
        {
            if (Vector3.Distance(candidate, pos) < minDist)
            {
                return false;
            }
        }
        
        // Check terrain
        return IsValidBuildingSite(candidate);
    }
    
    bool IsValidBuildingSite(Vector3 localPos)
    {
        Vector3 worldPos = transform.TransformPoint(localPos) + Vector3.up * 100f;
        
        if (Physics.Raycast(worldPos, Vector3.down, out RaycastHit hit, 200f, terrainLayer))
        {
            float slope = Vector3.Angle(hit.normal, Vector3.up);
            if (slope > maxSlope) return false;
            if (hit.collider.CompareTag("Water")) return false;
            return true;
        }
        
        return false;
    }
    
    Vector3 SnapToTerrain(Vector3 worldPos)
    {
        Vector3 rayStart = worldPos + Vector3.up * 100f;
        
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 200f, terrainLayer))
        {
            return hit.point + Vector3.up * terrainOffset;
        }
        
        return worldPos;
    }
    
    void AlignToTerrain(GameObject building)
    {
        // Temporarily disable all colliders so raycast doesn't hit the building itself
        var colliders = building.GetComponentsInChildren<Collider>();
        foreach (var col in colliders) col.enabled = false;
        
        // Get world bounds from all renderers
        Bounds? worldBounds = null;
        foreach (Renderer r in building.GetComponentsInChildren<Renderer>())
        {
            if (worldBounds == null)
                worldBounds = r.bounds;
            else
            {
                var b = worldBounds.Value;
                b.Encapsulate(r.bounds);
                worldBounds = b;
            }
        }
        
        if (worldBounds == null)
        {
            Debug.LogWarning($"[Align] {building.name}: No renderers found");
            foreach (var col in colliders) col.enabled = true;
            return;
        }
        
        Bounds bounds = worldBounds.Value;
        float lowestY = bounds.min.y;
        
        // Raycast from building position to find terrain
        Vector3 rayStart = new Vector3(building.transform.position.x, building.transform.position.y + 200f, building.transform.position.z);
        
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 400f, terrainLayer))
        {
            float terrainY = hit.point.y;
            float adjustment = terrainY - lowestY + terrainOffset;
            
            building.transform.position += Vector3.up * adjustment;
            
            Debug.Log($"[Align] {building.name}: terrain={terrainY:F2}, boundsMin={lowestY:F2}, adjusted={adjustment:F2}, newY={building.transform.position.y:F2}");
        }
        else
        {
            Debug.LogWarning($"[Align] {building.name}: No terrain hit! rayStart={rayStart}, terrainLayer={terrainLayer.value}");
        }
        
        // Re-enable colliders
        foreach (var col in colliders) col.enabled = true;
    }
    
    void PlaceBuilding(Vector3 localPos)
    {
        GameObject prefab = buildingPrefabs[rng.Next(buildingPrefabs.Length)];
        
        Vector3 worldPos = transform.TransformPoint(localPos);
        Vector3 snappedPos = SnapToTerrain(worldPos);
        
        // Face toward center with some randomness
        Vector3 toCenter = (transform.position - snappedPos).normalized;
        float baseAngle = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
        
        // Snap to 90 degrees, sometimes random
        float angle;
        if (rng.NextDouble() < 0.7f)
        {
            angle = Mathf.Round(baseAngle / 90f) * 90f;
        }
        else
        {
            angle = rng.Next(4) * 90f;
        }
        
        // Apply rotation offset to fix sideways prefabs
        angle += buildingRotationOffset;
        
        // Apply both Y rotation (facing) and X rotation (tilt fix)
        Quaternion rotation = Quaternion.Euler(buildingTiltOffset, angle, 0);
        
        GameObject building = Instantiate(prefab, snappedPos, rotation, townParent);
        building.name = $"Building_{buildingPositions.Count}";
        
        // Adjust height based on actual bounds after rotation
        AlignToTerrain(building);
        
        buildingPositions.Add(localPos);
        
        // Maybe add fence around building
        if (generateFences && fencePrefabs != null && fencePrefabs.Length > 0)
        {
            if (rng.NextDouble() < fenceChance)
            {
                PlaceFenceAround(snappedPos, angle);
            }
        }
        
        // Maybe add lantern nearby
        if (lanternPrefab != null && rng.NextDouble() < lanternChance)
        {
            Vector3 lanternOffset = new Vector3(
                (float)(rng.NextDouble() - 0.5) * 6f,
                0,
                (float)(rng.NextDouble() - 0.5) * 6f
            );
            Vector3 lanternPos = SnapToTerrain(snappedPos + lanternOffset);
            Instantiate(lanternPrefab, lanternPos, Quaternion.Euler(0, rng.Next(360), 0), townParent);
        }
    }
    
    void PlaceFenceAround(Vector3 buildingPos, float buildingAngle)
    {
        GameObject fencePrefab = fencePrefabs[rng.Next(fencePrefabs.Length)];
        float fenceDistance = 5f + (float)rng.NextDouble() * 3f;
        int fenceCount = rng.Next(2, 5);
        float startAngle = (float)rng.NextDouble() * 360f;
        
        for (int i = 0; i < fenceCount; i++)
        {
            float angle = startAngle + i * (360f / fenceCount) + (float)(rng.NextDouble() - 0.5) * 30f;
            float rad = angle * Mathf.Deg2Rad;
            
            Vector3 fencePos = buildingPos + new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad)) * fenceDistance;
            fencePos = SnapToTerrain(fencePos);
            
            Instantiate(fencePrefab, fencePos, Quaternion.Euler(0, angle + 90f, 0), townParent);
        }
    }
    
    void ScatterProps()
    {
        int propCount = Mathf.RoundToInt(buildingPositions.Count * propDensity * 5f);
        
        for (int i = 0; i < propCount; i++)
        {
            // Random position near a building
            Vector3 basePos = buildingPositions[rng.Next(buildingPositions.Count)];
            Vector2 offset = Random.insideUnitCircle * 8f;
            Vector3 propLocalPos = basePos + new Vector3(offset.x, 0, offset.y);
            
            // Check not too close to buildings
            bool valid = true;
            foreach (Vector3 bPos in buildingPositions)
            {
                if (Vector3.Distance(propLocalPos, bPos) < propSpacing)
                {
                    valid = false;
                    break;
                }
            }
            
            // Check not too close to center
            if (propLocalPos.magnitude < centerRadius + 2f) valid = false;
            
            // Check within town
            if (propLocalPos.magnitude > townRadius) valid = false;
            
            if (valid)
            {
                GameObject prefab = propPrefabs[rng.Next(propPrefabs.Length)];
                Vector3 worldPos = transform.TransformPoint(propLocalPos);
                Vector3 snappedPos = SnapToTerrain(worldPos);
                
                float rotation = (float)rng.NextDouble() * 360f;
                Instantiate(prefab, snappedPos, Quaternion.Euler(0, rotation, 0), townParent);
            }
        }
    }
    
    [ContextMenu("Clear Town")]
    public void ClearTown()
    {
        if (townParent != null)
        {
            DestroyImmediate(townParent.gameObject);
        }
        buildingPositions.Clear();
    }
    
    [ContextMenu("Regenerate (New Seed)")]
    public void RegenerateNewSeed()
    {
        seed = 0;
        GenerateTown();
    }
    
    [ContextMenu("Move to Player")]
    public void MoveToPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            transform.position = player.transform.position;
            Debug.Log($"[SimpleTownGenerator] Moved to player at {transform.position}");
        }
        else
        {
            Debug.LogWarning("[SimpleTownGenerator] No Player found! Make sure player has 'Player' tag.");
        }
    }
    
    [ContextMenu("Move to Camera")]
    public void MoveToCamera()
    {
        #if UNITY_EDITOR
        if (UnityEditor.SceneView.lastActiveSceneView != null)
        {
            Camera sceneCam = UnityEditor.SceneView.lastActiveSceneView.camera;
            Vector3 pos = sceneCam.transform.position + sceneCam.transform.forward * 50f;
            
            // Snap to terrain
            if (Physics.Raycast(pos + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 200f, terrainLayer))
            {
                pos = hit.point;
            }
            
            transform.position = pos;
            Debug.Log($"[SimpleTownGenerator] Moved to {transform.position}");
        }
        #endif
    }
    
    void OnDrawGizmosSelected()
    {
        // Town radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, townRadius);
        
        // Center area
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, centerRadius);
        
        // Draw street lines
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f); // Orange
        float angleStep = 360f / numStreets;
        for (int i = 0; i < numStreets; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 start = transform.position + dir * centerRadius;
            Vector3 end = transform.position + dir * townRadius * 0.9f;
            Gizmos.DrawLine(start, end);
            
            // Draw street width
            Vector3 perp = new Vector3(-dir.z, 0, dir.x) * streetWidth * 0.5f;
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.2f);
            Gizmos.DrawLine(start + perp, end + perp);
            Gizmos.DrawLine(start - perp, end - perp);
        }
        
        // Building positions
        Gizmos.color = Color.cyan;
        foreach (Vector3 pos in buildingPositions)
        {
            Gizmos.DrawWireCube(transform.TransformPoint(pos), Vector3.one * 4f);
        }
    }
    
    [ContextMenu("Debug Terrain Raycast")]
    public void DebugTerrainRaycast()
    {
        Vector3 testPos = transform.position + Vector3.up * 100f;
        if (Physics.Raycast(testPos, Vector3.down, out RaycastHit hit, 200f, terrainLayer))
        {
            Debug.Log($"[SimpleTownGenerator] Terrain hit at Y={hit.point.y}, collider={hit.collider.name}, layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}");
        }
        else
        {
            Debug.LogWarning($"[SimpleTownGenerator] No terrain hit! Check terrainLayer mask (current: {terrainLayer.value})");
        }
    }
    
    [ContextMenu("Re-Align All Children To Terrain")]
    public void RealignAllChildren()
    {
        if (townParent == null)
        {
            // Find existing town parent
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Town_"))
                {
                    townParent = child;
                    break;
                }
            }
        }
        
        if (townParent == null)
        {
            Debug.LogWarning("[SimpleTownGenerator] No town found to realign");
            return;
        }
        
        int count = 0;
        foreach (Transform child in townParent)
        {
            AlignToTerrain(child.gameObject);
            count++;
        }
        
        Debug.Log($"[SimpleTownGenerator] Re-aligned {count} objects to terrain");
    }
}
