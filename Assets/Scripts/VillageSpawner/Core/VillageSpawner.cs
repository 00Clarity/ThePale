using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ThePale.Core;

namespace ThePale.Spawner
{
    /// <summary>
    /// Spawns a complete village with buildings and NPCs.
    /// Place this component where you want the village center to be.
    /// 
    /// USAGE:
    /// 1. Create a VillageTemplate (Right-click → Create → The Pale → Village Template)
    /// 2. Create BuildingDefinitions and NPCDefinitions for your content
    /// 3. Add this component to an empty GameObject at your village location
    /// 4. Assign the template
    /// 5. Click "Spawn Village" in inspector (or call SpawnVillage() at runtime)
    /// 
    /// The spawner will:
    /// - Place buildings according to the template layout
    /// - Snap them to terrain
    /// - Add Location components
    /// - Spawn NPCs
    /// - Assign homes and workplaces
    /// - Register everything with VillageManager (if present)
    /// </summary>
    public class VillageSpawner : MonoBehaviour
    {
        // ============================================
        // SETTINGS
        // ============================================

        [Header("Template")]
        [Tooltip("The village template defining what to spawn")]
        public VillageTemplate template;

        [Header("Override Settings")]
        [Tooltip("Override the village name from template")]
        public string villageName = "";

        [Tooltip("Override random seed. 0 = use template seed or random.")]
        public int seedOverride = 0;

        [Header("NPC Model")]
        [Tooltip("Prefab to use as NPC visual model (e.g. DunmerVillager). If set, spawned NPCs get this model + full AI.")]
        public GameObject npcModelPrefab;

        [Tooltip("Animator controller for NPCs (e.g. VillagerController)")]
        public RuntimeAnimatorController npcAnimatorController;

        [Header("Terrain")]
        [Tooltip("Snap buildings to terrain")]
        public bool snapToTerrain = true;

        [Tooltip("Additional Y offset after snapping")]
        public float globalYOffset = 0f;

        [Header("Debug")]
        [Tooltip("Draw gizmos showing village area and building positions")]
        public bool showDebugGizmos = true;

        [Tooltip("Log detailed spawn information")]
        public bool verboseLogging = false;

        [Header("Spawned Content (Read Only)")]
        [SerializeField] private List<GameObject> _spawnedBuildings = new List<GameObject>();
        [SerializeField] private List<GameObject> _spawnedNPCs = new List<GameObject>();
        [SerializeField] private bool _hasSpawned = false;

        // ============================================
        // RUNTIME DATA
        // ============================================

        private List<SpawnedBuildingData> buildingData = new List<SpawnedBuildingData>();
        private System.Random rng;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public IReadOnlyList<GameObject> SpawnedBuildings => _spawnedBuildings;
        public IReadOnlyList<GameObject> SpawnedNPCs => _spawnedNPCs;
        public bool HasSpawned => _hasSpawned;
        public Vector3 VillageCenter => transform.position;

        // ============================================
        // PUBLIC METHODS
        // ============================================

        /// <summary>
        /// Spawn the village. Can be called from editor or runtime.
        /// </summary>
        public void SpawnVillage()
        {
            if (template == null)
            {
                Debug.LogError("[VillageSpawner] No template assigned!");
                return;
            }

            // Clear any existing spawned content
            ClearVillage();

            // Initialize RNG
            int seed = seedOverride != 0 ? seedOverride : 
                       (template.seed != 0 ? template.seed : Random.Range(1, int.MaxValue));
            rng = new System.Random(seed);

            Log($"Spawning village '{GetVillageName()}' with seed {seed}");

            // Create container
            GameObject container = new GameObject(GetVillageName());
            container.transform.position = transform.position;
            container.transform.parent = transform;

            // Spawn buildings
            SpawnBuildings(container.transform);

            // Spawn NPCs
            SpawnNPCs(container.transform);

            // Register with VillageManager if available
            if (VillageManager.Instance != null)
            {
                VillageManager.Instance.RefreshEntityLists();
            }

            // Rebake NavMesh now that buildings are placed.
            // Includes terrain + building walls, leaves doorways open.
            RebakeNavMesh();
            
            _hasSpawned = true;
            Log($"Village complete: {_spawnedBuildings.Count} buildings, {_spawnedNPCs.Count} NPCs");
        }

        /// <summary>
        /// Clear all spawned content.
        /// </summary>
        public void ClearVillage()
        {
            // Destroy buildings
            foreach (var building in _spawnedBuildings)
            {
                if (building != null)
                {
                    if (Application.isPlaying)
                        Destroy(building);
                    else
                        DestroyImmediate(building);
                }
            }
            _spawnedBuildings.Clear();

            // Destroy NPCs
            foreach (var npc in _spawnedNPCs)
            {
                if (npc != null)
                {
                    if (Application.isPlaying)
                        Destroy(npc);
                    else
                        DestroyImmediate(npc);
                }
            }
            _spawnedNPCs.Clear();

            // Clear container
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            buildingData.Clear();
            _hasSpawned = false;

            Log("Village cleared");
        }

        // ============================================
        // BUILDING SPAWNING
        // ============================================

        private void SpawnBuildings(Transform container)
        {
            if (template.buildings == null || template.buildings.Length == 0)
            {
                Log("No buildings defined in template");
                return;
            }

            GameObject buildingsContainer = new GameObject("Buildings");
            buildingsContainer.transform.parent = container;
            buildingsContainer.transform.localPosition = Vector3.zero;

            // Sort by priority (higher first)
            List<BuildingSpawnRequest> requests = new List<BuildingSpawnRequest>();
            foreach (var entry in template.buildings)
            {
                if (entry.definition == null) continue;
                for (int i = 0; i < entry.count; i++)
                {
                    requests.Add(new BuildingSpawnRequest
                    {
                        definition = entry.definition,
                        required = entry.required,
                        index = i
                    });
                }
            }
            requests.Sort((a, b) => b.definition.priority.CompareTo(a.definition.priority));

            // Spawn each building
            foreach (var request in requests)
            {
                Vector3? position = FindBuildingPosition(request.definition);
                if (position.HasValue)
                {
                    SpawnBuilding(request.definition, position.Value, request.index, buildingsContainer.transform);
                }
                else if (request.required)
                {
                    Debug.LogWarning($"[VillageSpawner] Failed to place required building: {request.definition.buildingName}");
                }
            }
        }

        private Vector3? FindBuildingPosition(BuildingDefinition definition)
        {
            float radius = template.villageRadius;
            float minSpacing = Mathf.Max(definition.minSpacing, template.minBuildingSpacing);

            for (int attempt = 0; attempt < template.maxPlacementAttempts; attempt++)
            {
                Vector3 candidate = GeneratePosition(radius, attempt);

                // Check spacing from other buildings
                bool validPosition = true;
                foreach (var existing in buildingData)
                {
                    float distance = Vector3.Distance(candidate, existing.position);
                    float requiredSpacing = Mathf.Max(minSpacing, existing.definition.minSpacing);
                    if (distance < requiredSpacing)
                    {
                        validPosition = false;
                        break;
                    }
                }

                if (validPosition)
                {
                    // Check terrain slope if needed
                    if (snapToTerrain && !definition.alignToTerrain)
                    {
                        if (!TerrainUtility.IsFlatTerrain(candidate, 45f))
                        {
                            validPosition = false;
                        }
                    }
                }

                if (validPosition)
                {
                    return candidate;
                }
            }

            return null;
        }

        private Vector3 GeneratePosition(float radius, int attempt)
        {
            Vector3 center = transform.position;

            switch (template.layout)
            {
                case VillageLayout.Clustered:
                    // Earlier placements (higher priority) closer to center
                    float clusterRadius = radius * (0.3f + (float)attempt / template.maxPlacementAttempts * 0.7f);
                    return center + RandomInCircle(clusterRadius);

                case VillageLayout.Grid:
                    // Approximate grid
                    int gridSize = Mathf.CeilToInt(Mathf.Sqrt(template.TotalBuildings));
                    float spacing = radius * 2f / gridSize;
                    int x = attempt % gridSize;
                    int z = attempt / gridSize;
                    Vector3 gridPos = new Vector3(
                        (x - gridSize / 2f) * spacing,
                        0,
                        (z - gridSize / 2f) * spacing
                    );
                    // Add some randomness
                    gridPos += RandomInCircle(spacing * 0.3f);
                    return center + gridPos;

                case VillageLayout.Linear:
                    // Along a line
                    float t = (float)attempt / template.TotalBuildings;
                    float linePos = (t - 0.5f) * radius * 2f;
                    return center + new Vector3(linePos, 0, RandomRange(-radius * 0.2f, radius * 0.2f));

                case VillageLayout.Ring:
                    // In a ring
                    float angle = (float)attempt / template.TotalBuildings * Mathf.PI * 2f;
                    angle += RandomRange(-0.2f, 0.2f);
                    float ringRadius = radius * 0.7f + RandomRange(-radius * 0.1f, radius * 0.1f);
                    return center + new Vector3(Mathf.Cos(angle) * ringRadius, 0, Mathf.Sin(angle) * ringRadius);

                case VillageLayout.Random:
                default:
                    return center + RandomInCircle(radius);
            }
        }

        private void SpawnBuilding(BuildingDefinition definition, Vector3 position, int index, Transform parent)
        {
            // Snap to terrain
            if (snapToTerrain)
            {
                position = TerrainUtility.SnapToTerrain(position, definition.terrainYOffset + globalYOffset);
            }

            // Create building
            GameObject building;
            if (definition.prefab != null)
            {
                building = Instantiate(definition.prefab, position, Quaternion.identity, parent);
            }
            else
            {
                // Placeholder cube
                building = GameObject.CreatePrimitive(PrimitiveType.Cube);
                building.transform.position = position;
                building.transform.parent = parent;
                building.transform.localScale = new Vector3(4, 3, 4);
            }

            building.name = $"{definition.buildingName}_{index + 1}";

            // Apply scale and rotation
            building.transform.localScale = Vector3.Scale(building.transform.localScale, definition.scale);
            building.transform.rotation = Quaternion.Euler(definition.rotationOffset);

            // Align to terrain slope if needed
            if (snapToTerrain && definition.alignToTerrain)
            {
                TerrainUtility.SnapTransformToTerrain(building.transform, definition.terrainYOffset + globalYOffset, true);
            }

            // Add Location component
            Location location = building.GetComponent<Location>();
            if (location == null)
            {
                location = building.AddComponent<Location>();
            }

            location.locationName = building.name;
            location.locationType = definition.locationType;
            location.maxOccupants = definition.maxOccupants;
            location.openHour = definition.openHour;
            location.closeHour = definition.closeHour;

            // Create occupant spots
            Vector3[] spotOffsets = definition.GetOccupantSpots();
            Transform[] spots = new Transform[spotOffsets.Length];
            for (int i = 0; i < spotOffsets.Length; i++)
            {
                GameObject spot = new GameObject($"Spot_{i + 1}");
                spot.transform.parent = building.transform;
                spot.transform.localPosition = spotOffsets[i];
                spots[i] = spot.transform;
            }
            location.occupantSpots = spots;

            // Add MeshColliders to all mesh children so player can't walk through walls.
            // These colliders also block the NavMesh (baked with PhysicsColliders mode).
            AddBuildingColliders(building);
            
            // Mark building as static for performance
            building.isStatic = true;
            foreach (Transform child in building.GetComponentsInChildren<Transform>())
            {
                if (child.name.StartsWith("Spot_")) continue;
                child.gameObject.isStatic = true;
            }

            // Track
            _spawnedBuildings.Add(building);
            buildingData.Add(new SpawnedBuildingData
            {
                gameObject = building,
                location = location,
                definition = definition,
                position = position
            });

            Log($"Spawned building: {building.name} at {position}");
        }

        // ============================================
        // NPC SPAWNING
        // ============================================

        private void SpawnNPCs(Transform container)
        {
            if (template.npcs == null || template.npcs.Length == 0)
            {
                Log("No NPCs defined in template");
                return;
            }

            GameObject npcsContainer = new GameObject("NPCs");
            npcsContainer.transform.parent = container;
            npcsContainer.transform.localPosition = Vector3.zero;

            // Get available homes and workplaces
            List<Location> homes = GetBuildingsByType(LocationType.Home);
            Dictionary<LocationType, List<Location>> workplaces = new Dictionary<LocationType, List<Location>>();

            foreach (var data in buildingData)
            {
                if (data.definition.locationType != LocationType.Home)
                {
                    if (!workplaces.ContainsKey(data.definition.locationType))
                        workplaces[data.definition.locationType] = new List<Location>();
                    workplaces[data.definition.locationType].Add(data.location);
                }
            }

            // Track home assignments
            Dictionary<Location, int> homeAssignments = new Dictionary<Location, int>();
            foreach (var home in homes)
            {
                homeAssignments[home] = 0;
            }

            // Spawn each NPC
            int totalIndex = 0;
            foreach (var entry in template.npcs)
            {
                if (entry.definition == null) continue;

                for (int i = 0; i < entry.count; i++)
                {
                    // Find home
                    Location home = FindAvailableHome(homes, homeAssignments);
                    if (home == null)
                    {
                        Debug.LogWarning($"[VillageSpawner] No available home for NPC {entry.definition.baseName}");
                        continue;
                    }

                    // Find workplace
                    Location workplace = null;
                    if (!entry.definition.noWorkplaceNeeded)
                    {
                        workplace = FindWorkplace(entry.definition.workplaceType, workplaces);
                    }

                    SpawnNPC(entry.definition, i, home, workplace, npcsContainer.transform);
                    homeAssignments[home]++;
                    totalIndex++;
                }
            }
        }

        private Location FindAvailableHome(List<Location> homes, Dictionary<Location, int> assignments)
        {
            // Find home with fewest assignments that still has space
            Location best = null;
            int bestCount = int.MaxValue;

            foreach (var home in homes)
            {
                int assigned = assignments.ContainsKey(home) ? assignments[home] : 0;
                if (assigned < home.Capacity && assigned < bestCount)
                {
                    best = home;
                    bestCount = assigned;
                }
            }

            return best;
        }

        private Location FindWorkplace(LocationType type, Dictionary<LocationType, List<Location>> workplaces)
        {
            // First try exact type
            if (workplaces.ContainsKey(type) && workplaces[type].Count > 0)
            {
                return workplaces[type][rng.Next(workplaces[type].Count)];
            }

            // Fallback to generic workplace
            if (workplaces.ContainsKey(LocationType.Workplace) && workplaces[LocationType.Workplace].Count > 0)
            {
                return workplaces[LocationType.Workplace][rng.Next(workplaces[LocationType.Workplace].Count)];
            }

            // Fallback to any non-home
            foreach (var kvp in workplaces)
            {
                if (kvp.Value.Count > 0)
                    return kvp.Value[rng.Next(kvp.Value.Count)];
            }

            return null;
        }

        private void SpawnNPC(NPCDefinition definition, int index, Location home, Location workplace, Transform parent)
        {
            Vector3 spawnPos = home.transform.position + Vector3.up * 0.5f;
            if (snapToTerrain)
            {
                spawnPos = TerrainUtility.SnapToTerrain(spawnPos, 0.1f);
            }

            string npcName = definition.GenerateName(index);

            // --- INSTANTIATE ---
            // Use the role-specific prefab if the NPCDefinition has one,
            // otherwise fall back to the global npcModelPrefab.
            // Instantiate directly (not as a child) so the Animator, skeleton,
            // and SkinnedMeshRenderers all stay on the same root object.
            GameObject prefabToUse = definition.prefab != null ? definition.prefab : npcModelPrefab;
            GameObject npcObj;
            if (prefabToUse != null)
            {
                npcObj = Instantiate(prefabToUse, spawnPos, Quaternion.identity, parent);

                // Strip VillagerWander — village schedule replaces it
                StripComponent<VillagerWander>(npcObj);
            }
            else
            {
                // Placeholder capsule
                npcObj = new GameObject($"NPC_{npcName}");
                npcObj.transform.position = spawnPos;
                npcObj.transform.parent = parent;
                GameObject capsuleVis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                capsuleVis.transform.parent = npcObj.transform;
                capsuleVis.transform.localPosition = new Vector3(0, 1f, 0);
                capsuleVis.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
                var primCollider = capsuleVis.GetComponent<CapsuleCollider>();
                if (primCollider != null)
                {
                    if (Application.isPlaying) Destroy(primCollider);
                    else DestroyImmediate(primCollider);
                }
            }

            npcObj.name = $"NPC_{npcName}";
            npcObj.transform.localScale = Vector3.one;

            // --- ENSURE CORE COMPONENTS (reuse from prefab or add) ---

            CapsuleCollider capsule = npcObj.GetComponent<CapsuleCollider>();
            if (capsule == null)
            {
                capsule = npcObj.AddComponent<CapsuleCollider>();
                capsule.radius = 0.3f;
                capsule.height = 1.8f;
                capsule.center = new Vector3(0, 0.9f, 0);
            }

            NavMeshAgent agent = npcObj.GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                agent = npcObj.AddComponent<NavMeshAgent>();
                agent.speed = 1.5f;
                agent.angularSpeed = 120f;
                agent.acceleration = 8f;
                agent.stoppingDistance = 0.5f;
            }
            agent.baseOffset = 0f;
            
            // Immediately warp agent to nearest NavMesh point.
            // Must happen right after AddComponent — the agent auto-places 
            // itself on enable and can end up underground if spawn pos
            // isn't directly on the NavMesh.
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(spawnPos, out navHit, 50f, NavMesh.AllAreas))
            {
                agent.Warp(navHit.position);
            }

            Animator animator = npcObj.GetComponent<Animator>();
            if (animator == null)
            {
                animator = npcObj.AddComponent<Animator>();
            }
            // Override controller if one is explicitly specified on the spawner
            if (npcAnimatorController != null)
                animator.runtimeAnimatorController = npcAnimatorController;
            animator.applyRootMotion = false;

            HealthSystem health = npcObj.GetComponent<HealthSystem>();
            if (health == null)
            {
                health = npcObj.AddComponent<HealthSystem>();
                health.maxHealth = 100f;
                health.currentHealth = 100f;
                health.canRegenerate = false;
            }

            HostileVillagerAI ai = npcObj.GetComponent<HostileVillagerAI>();
            if (ai == null)
            {
                ai = npcObj.AddComponent<HostileVillagerAI>();
                ai.wanderRadius = 15f;
                ai.minWaitTime = 3f;
                ai.maxWaitTime = 8f;
                ai.walkSpeed = 1.25f;
                ai.chaseSpeed = 3.5f;
                ai.attackRange = 2f;
                ai.attackCooldown = 1.5f;
                ai.attackDamage = 15f;
                ai.attackWindup = 0.4f;
            }
            ai.animator = animator;
            // Tell the AI to defer to village schedule instead of random wandering
            ai.useVillageSchedule = true;

            // --- VILLAGE SIMULATION COMPONENTS ---
            // Add NPCIdentity (auto-adds NPCNeeds, NPCSchedule, NPCMovement via RequireComponent)
            NPCIdentity identity = npcObj.GetComponent<NPCIdentity>();
            if (identity == null)
                identity = npcObj.AddComponent<NPCIdentity>();
            identity.npcName = npcName;
            identity.archetype = definition.archetype;
            identity.age = definition.GenerateAge();
            identity.home = home;
            identity.workplace = workplace;

            // Configure Needs
            NPCNeeds needs = npcObj.GetComponent<NPCNeeds>();
            if (needs != null)
            {
                needs.SetNeeds(definition.startingHunger, definition.startingEnergy, definition.startingGold);
            }

            // Enable NPCSchedule — it drives the daily routine
            NPCSchedule schedule = npcObj.GetComponent<NPCSchedule>();
            if (schedule != null)
            {
                schedule.hasJob = definition.hasJob && workplace != null;
                schedule.workStartHour = definition.workStartHour;
                schedule.workEndHour = definition.workEndHour;
                schedule.visitsTavern = definition.visitsTavern;
                schedule.tavernChance = definition.tavernChance;
                schedule.enabled = true;
            }

            // Teleport to home
            identity.TeleportTo(home);

            _spawnedNPCs.Add(npcObj);
            Log($"Spawned NPC: {npcName} ({definition.archetype}) | Home: {home.locationName} | Work: {workplace?.locationName ?? "None"}");
        }

        // ============================================
        // HELPERS
        // ============================================

        /// <summary>
        /// Remove a component from a GameObject (handles play mode vs editor).
        /// </summary>
        private void StripComponent<T>(GameObject obj) where T : Component
        {
            T component = obj.GetComponent<T>();
            if (component != null)
            {
                if (Application.isPlaying)
                    Destroy(component);
                else
                    DestroyImmediate(component);
            }
        }

        /// <summary>
        /// Add MeshColliders to all mesh children of a building so players/NPCs can't walk through.
        /// </summary>
        private void AddBuildingColliders(GameObject building)
        {
            int colliderCount = 0;
            int obstacleCount = 0;

            // Add colliders to MeshFilter children
            MeshFilter[] meshFilters = building.GetComponentsInChildren<MeshFilter>();
            foreach (var mf in meshFilters)
            {
                if (mf.sharedMesh == null) continue;
                
                // Add MeshCollider if missing (blocks player via physics)
                if (mf.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                    colliderCount++;
                }
                
                // Add NavMeshObstacle so NPCs are blocked by the same walls.
                // Carving cuts a hole in the NavMesh around this piece.
                if (mf.GetComponent<NavMeshObstacle>() == null)
                {
                    NavMeshObstacle obs = mf.gameObject.AddComponent<NavMeshObstacle>();
                    obs.carving = true;
                    obs.shape = NavMeshObstacleShape.Box;
                    
                    // Size from mesh bounds
                    Bounds b = mf.sharedMesh.bounds;
                    obs.size = b.size;
                    obs.center = b.center;
                    
                    obstacleCount++;
                }
            }

            // Add colliders to SkinnedMeshRenderer children (rare for buildings)
            SkinnedMeshRenderer[] skinned = building.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var smr in skinned)
            {
                if (smr.sharedMesh == null) continue;
                
                if (smr.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = smr.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = smr.sharedMesh;
                    mc.convex = false;
                    colliderCount++;
                }
                
                if (smr.GetComponent<NavMeshObstacle>() == null)
                {
                    NavMeshObstacle obs = smr.gameObject.AddComponent<NavMeshObstacle>();
                    obs.carving = true;
                    obs.shape = NavMeshObstacleShape.Box;
                    
                    Bounds b = smr.sharedMesh.bounds;
                    obs.size = b.size;
                    obs.center = b.center;
                    
                    obstacleCount++;
                }
            }

            Log($"Added {colliderCount} colliders, {obstacleCount} NavMeshObstacles to {building.name}");
        }

        private List<Location> GetBuildingsByType(LocationType type)
        {
            List<Location> result = new List<Location>();
            foreach (var data in buildingData)
            {
                if (data.definition.locationType == type)
                    result.Add(data.location);
            }
            return result;
        }

        private string GetVillageName()
        {
            if (!string.IsNullOrEmpty(villageName))
                return villageName;
            if (template != null && !string.IsNullOrEmpty(template.villageBaseName))
                return template.villageBaseName;
            return "Village";
        }

        private Vector3 RandomInCircle(float radius)
        {
            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Sqrt((float)rng.NextDouble()) * radius;
            return new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r);
        }

        private float RandomRange(float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private void Log(string message)
        {
            if (verboseLogging)
            {
                Debug.Log($"[VillageSpawner] {message}");
            }
        }

        // ============================================
        // GIZMOS
        // ============================================

        void OnDrawGizmos()
        {
            if (!showDebugGizmos || template == null) return;

            // Draw village radius
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            DrawCircle(transform.position, template.villageRadius, 32);

            // Draw center
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 1f);
        }

        void OnDrawGizmosSelected()
        {
            if (template == null) return;

            // Draw village area more prominently
            Gizmos.color = Color.green;
            DrawCircle(transform.position, template.villageRadius, 64);

            // Draw building positions if spawned
            Gizmos.color = Color.blue;
            foreach (var data in buildingData)
            {
                Gizmos.DrawWireCube(data.position + Vector3.up, Vector3.one * 2f);
            }
        }

        /// <summary>
        /// Rebake NavMesh after buildings are placed.
        /// Calls BakeNavMesh on the terrain's PaleIslandGenerator which
        /// already has the NavMeshSurface setup.
        /// </summary>
        private void RebakeNavMesh()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                Log("No terrain found, skipping NavMesh rebake");
                return;
            }
            
            var generator = terrain.GetComponent<PaleIslandGenerator>();
            if (generator != null)
            {
                generator.BakeNavMesh();
                Log("NavMesh rebaked with building geometry");
            }
            else
            {
                Log("No PaleIslandGenerator found on terrain, skipping NavMesh rebake");
            }
        }

        private void DrawCircle(Vector3 center, float radius, int segments)
        {
            float angleStep = 360f / segments;
            Vector3 prevPoint = center + new Vector3(radius, 0, 0);

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }
        }

        // ============================================
        // DATA STRUCTURES
        // ============================================

        private struct BuildingSpawnRequest
        {
            public BuildingDefinition definition;
            public bool required;
            public int index;
        }

        private class SpawnedBuildingData
        {
            public GameObject gameObject;
            public Location location;
            public BuildingDefinition definition;
            public Vector3 position;
        }
        
    }
}
