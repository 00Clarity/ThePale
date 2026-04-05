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

        [Header("Interactables")]
        [Tooltip("If true, spawner will NOT spawn BuildingDefinition interactables (forces empty building shells).")]
        public bool disableAllInteractables = false;

        [Header("Terrain Controls (Overrides)")]
        [Tooltip("If true, use the values below instead of the VillageTemplate terrain settings.")]
        public bool overrideTerrainControls = false;

        [Tooltip("Max slope (degrees) allowed for upright buildings (alignToTerrain=false).")]
        [Range(0f, 60f)]
        public float maxSlopeAngleDegreesOverride = 12f;

        [Tooltip("If a candidate is too steep, search within this radius (meters) for a flatter nearby spot. 0 disables.")]
        [Range(0f, 60f)]
        public float flatSpotSearchRadiusOverride = 18f;

        [Header("Terracing (Overrides)")]
        [Tooltip("If true, flattens terrain under each upright building footprint (prevents downhill gaps).")]
        public bool enableTerracingOverride = true;

        [Tooltip("Footprint radius multiplier used for terracing (1 = use footprint estimate).")]
        [Range(0.5f, 1.5f)]
        public float terraceFootprintMultiplierOverride = 0.95f;

        [Tooltip("Blend ring width (meters) for smoothing terrace edge into the hillside.")]
        [Range(0f, 25f)]
        public float terraceBlendWidthOverride = 6f;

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
        /// Colony / player order: spawn one building at a world position (full setup + NavMesh rebake).
        /// Deduct resources in ThePale.Core.ColonyPlayerOrders (or equivalent) before calling.
        /// </summary>
        public GameObject SpawnSingleBuildingAt(BuildingDefinition definition, Vector3 worldPosition)
        {
            if (definition == null)
            {
                Debug.LogError("[VillageSpawner] SpawnSingleBuildingAt: null definition");
                return null;
            }

            Transform parent = GetOrCreateColonyBuildingsRoot();
            int index = _spawnedBuildings.Count;
            SpawnBuilding(definition, worldPosition, index, parent);

            if (_spawnedBuildings.Count == 0)
                return null;

            GameObject built = _spawnedBuildings[_spawnedBuildings.Count - 1];
            if (VillageManager.Instance != null)
                VillageManager.Instance.RefreshEntityLists();
            RebakeNavMesh();
            return built;
        }

        Transform GetOrCreateColonyBuildingsRoot()
        {
            const string rootName = "ColonyBuildings_Runtime";
            Transform existing = transform.Find(rootName);
            if (existing != null)
                return existing;
            GameObject go = new GameObject(rootName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            return go.transform;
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

            // Spawn each building — layoutSlotIndex drives Grid/Ring/Linear (not collision-retry index)
            for (int layoutSlot = 0; layoutSlot < requests.Count; layoutSlot++)
            {
                BuildingSpawnRequest request = requests[layoutSlot];
                Vector3? position = FindBuildingPosition(request.definition, layoutSlot);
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

        private Vector3? FindBuildingPosition(BuildingDefinition definition, int layoutSlotIndex)
        {
            float radius = template.villageRadius;
            float minSpacing = Mathf.Max(definition.minSpacing, template.minBuildingSpacing);
            float newFootprint = GetFootprintRadius(definition);

            for (int attempt = 0; attempt < template.maxPlacementAttempts; attempt++)
            {
                Vector3 candidate = GeneratePosition(radius, layoutSlotIndex, attempt);

                bool validPosition = true;
                Vector2 candXZ = new Vector2(candidate.x, candidate.z);
                foreach (var existing in buildingData)
                {
                    Vector2 exXZ = new Vector2(existing.position.x, existing.position.z);
                    float horizontal = Vector2.Distance(candXZ, exXZ);
                    float existingFootprint = GetFootprintRadius(existing.definition);
                    float required = Mathf.Max(minSpacing, newFootprint + existingFootprint + template.clearancePadding);
                    if (horizontal < required)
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
                        float maxSlope = ResolveMaxSlopeAngleDegrees();
                        float searchRadius = ResolveFlatSpotSearchRadius();

                        if (!TerrainUtility.IsFlatTerrain(candidate, maxSlope))
                        {
                            if (searchRadius > 0.01f)
                            {
                                candidate = TerrainUtility.FindFlatSpot(candidate, searchRadius, maxSlope, attempts: 28);
                                candXZ = new Vector2(candidate.x, candidate.z);
                            }

                            if (!TerrainUtility.IsFlatTerrain(candidate, maxSlope))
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

        private Vector3 GeneratePosition(float radius, int layoutSlotIndex, int retryAttempt)
        {
            Vector3 center = transform.position;
            int total = Mathf.Max(1, template.TotalBuildings);
            float spread = Mathf.Max(0.4f, template.spreadMultiplier);
            float densityBoost = Mathf.Clamp(Mathf.Sqrt(total) * 0.2f, 1f, 1.75f);

            switch (template.layout)
            {
                case VillageLayout.Clustered:
                {
                    float t = (float)retryAttempt / Mathf.Max(1, template.maxPlacementAttempts - 1);
                    float clusterRadius = radius * spread * densityBoost * Mathf.Lerp(0.5f, 1f, t);
                    float slotAngle = Mathf.Repeat(layoutSlotIndex * 2.39996323f, Mathf.PI * 2f);
                    float radialJitter = RandomRange(-0.12f, 0.12f) * clusterRadius;
                    float r = Mathf.Clamp(clusterRadius + radialJitter, radius * 0.12f, radius * 1.05f);
                    float wander = RandomRange(-0.35f, 0.35f) * clusterRadius;
                    Vector3 ring = new Vector3(Mathf.Cos(slotAngle), 0f, Mathf.Sin(slotAngle)) * (r * 0.65f + wander);
                    ring += RandomInCircle(clusterRadius * 0.45f);
                    return center + ring;
                }

                case VillageLayout.Grid:
                    int gridSize = Mathf.CeilToInt(Mathf.Sqrt(total));
                    float cell = radius * 2f * spread / Mathf.Max(1, gridSize);
                    int gx = layoutSlotIndex % gridSize;
                    int gz = layoutSlotIndex / gridSize;
                    Vector3 gridPos = new Vector3(
                        (gx - gridSize / 2f) * cell,
                        0,
                        (gz - gridSize / 2f) * cell
                    );
                    gridPos += RandomInCircle(cell * 0.42f);
                    gridPos += new Vector3(retryAttempt * 0.65f, 0f, retryAttempt * -0.35f);
                    return center + gridPos;

                case VillageLayout.Linear:
                    float tLin = total > 1 ? (float)layoutSlotIndex / (total - 1) : 0.5f;
                    float linePos = (tLin - 0.5f) * radius * 2f * spread;
                    return center + new Vector3(linePos, 0, RandomRange(-radius * 0.28f, radius * 0.28f) + retryAttempt * 0.55f);

                case VillageLayout.Ring:
                    float angle = (float)layoutSlotIndex / total * Mathf.PI * 2f;
                    angle += RandomRange(-0.35f, 0.35f) + retryAttempt * 0.28f;
                    float ringRadius = radius * (0.62f + RandomRange(0f, 0.18f)) * spread * densityBoost;
                    return center + new Vector3(Mathf.Cos(angle) * ringRadius, 0, Mathf.Sin(angle) * ringRadius);

                case VillageLayout.Random:
                default:
                    return center + RandomInCircle(radius * spread * densityBoost);
            }
        }

        /// <summary>Horizontal clearance radius (XZ) for spacing — mesh estimate or explicit field.</summary>
        float GetFootprintRadius(BuildingDefinition def)
        {
            if (def == null) return 4f;
            if (def.placementFootprintRadius > 0.01f)
                return def.placementFootprintRadius * Mathf.Max(Mathf.Abs(def.scale.x), Mathf.Abs(def.scale.z));
            if (def.prefab != null)
            {
                float est = EstimatePrefabHorizontalFootprint(def.prefab, def.scale);
                return Mathf.Max(est, def.minSpacing * 0.4f, 3f);
            }
            return Mathf.Max(def.minSpacing * 0.45f, 4f);
        }

        static float EstimatePrefabHorizontalFootprint(GameObject root, Vector3 definitionScale)
        {
            float maxR = 0f;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                Vector3 ls = mf.transform.lossyScale;
                float hx = b.extents.x * Mathf.Abs(ls.x);
                float hz = b.extents.z * Mathf.Abs(ls.z);
                float pieceR = Mathf.Max(hx, hz);
                Vector3 lp = root.transform.InverseTransformPoint(mf.transform.position);
                float offset = Mathf.Sqrt(lp.x * lp.x + lp.z * lp.z);
                maxR = Mathf.Max(maxR, offset + pieceR);
            }
            if (maxR < 0.05f)
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds wb = r.bounds;
                    maxR = Mathf.Max(maxR, Mathf.Max(wb.extents.x, wb.extents.z));
                }
            }
            float s = Mathf.Max(Mathf.Abs(definitionScale.x), Mathf.Abs(definitionScale.z), 0.01f);
            return Mathf.Max(maxR * s, 2f);
        }

        private void SpawnBuilding(BuildingDefinition definition, Vector3 position, int index, Transform parent)
        {
            // Snap to terrain
            if (snapToTerrain)
            {
                position = TerrainUtility.SnapToTerrain(position, definition.terrainYOffset + globalYOffset);
            }

            // Create building — preserve prefab root rotation (FBX / Blender axis fix), then apply definition.rotationOffset in world space
            GameObject building;
            Quaternion prefabWorldRotation = Quaternion.identity;
            if (definition.prefab != null)
                prefabWorldRotation = definition.prefab.transform.rotation;

            if (definition.prefab != null)
            {
                building = Instantiate(definition.prefab, position, prefabWorldRotation, parent);
            }
            else
            {
                building = GameObject.CreatePrimitive(PrimitiveType.Cube);
                building.transform.SetPositionAndRotation(position, prefabWorldRotation);
                building.transform.SetParent(parent, true);
                building.transform.localScale = new Vector3(4, 3, 4);
            }

            building.name = $"{definition.buildingName}_{index + 1}";

            building.transform.localScale = Vector3.Scale(building.transform.localScale, definition.scale);
            if (definition.rotationOffset.sqrMagnitude > 1e-8f)
                building.transform.rotation = Quaternion.Euler(definition.rotationOffset) * prefabWorldRotation;
            else
                building.transform.rotation = prefabWorldRotation;

            // Align to terrain slope if needed (before organic yaw so we spin around world up)
            if (snapToTerrain && definition.alignToTerrain)
            {
                TerrainUtility.SnapTransformToTerrain(building.transform, definition.terrainYOffset + globalYOffset, true);
            }

            if (template != null && template.randomYawDegrees > 0.01f)
            {
                float yaw = RandomRange(-template.randomYawDegrees, template.randomYawDegrees);
                building.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * building.transform.rotation;
            }

            // Hillside grounding: keep buildings from floating above terrain (better NavMesh access).
            // If the slope is steep, this may clip into the uphill side; prefer this over hovering gaps.
            if (snapToTerrain && !definition.alignToTerrain)
            {
                if (ResolveEnableTerracing())
                {
                    TerraceTerrainUnderBuilding(building, definition);
                    // Re-snap pivot after terrain changes before final grounding.
                    building.transform.position = TerrainUtility.SnapToTerrain(building.transform.position, definition.terrainYOffset + globalYOffset);
                }
                GroundBuildingToTerrain(building, definition);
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

            // Spawn optional interactables (kept separate for later gameplay systems).
            // This runs after AddBuildingColliders so props do not accidentally get NavMesh obstacles.
            SpawnBuildingInteractables(definition, building);
            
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

        void SpawnBuildingInteractables(BuildingDefinition definition, GameObject buildingRoot)
        {
            if (definition == null || buildingRoot == null) return;
            if (disableAllInteractables) return;
            if (!definition.spawnInteractables) return;
            if (definition.interactablesPrefab == null) return;

            Quaternion rot = definition.interactablesInheritRotation ? buildingRoot.transform.rotation : definition.interactablesPrefab.transform.rotation;
            GameObject props = Instantiate(definition.interactablesPrefab, buildingRoot.transform.position, rot, buildingRoot.transform);
            props.name = $"{buildingRoot.name}_Props";
            props.transform.localPosition += definition.interactablesLocalOffset;

            // Leave props non-static by default (likely to become interactive later).
            props.isStatic = false;
        }

        void GroundBuildingToTerrain(GameObject building, BuildingDefinition definition)
        {
            if (building == null) return;

            Bounds? boundsOpt = GetWorldBounds(building);
            if (boundsOpt == null) return;
            Bounds b = boundsOpt.Value;

            float footprint = GetFootprintRadius(definition);
            float r = Mathf.Max(1f, footprint * 0.65f);

            Vector3 c = building.transform.position;
            Vector3[] samples =
            {
                c,
                c + building.transform.forward * r,
                c - building.transform.forward * r,
                c + building.transform.right * r,
                c - building.transform.right * r
            };

            float minTerrainY = float.PositiveInfinity;
            for (int i = 0; i < samples.Length; i++)
            {
                if (TerrainUtility.TrySampleTerrainWorldY(samples[i], out float y))
                    minTerrainY = Mathf.Min(minTerrainY, y);
            }

            if (!float.IsFinite(minTerrainY)) return;

            float bottomY = b.min.y;
            float desiredBottomY = minTerrainY + definition.terrainYOffset + globalYOffset;
            float delta = bottomY - desiredBottomY;

            // Only adjust if we're floating (bottom above terrain).
            if (delta > 0.001f)
            {
                building.transform.position -= new Vector3(0f, delta, 0f);
            }
        }

        static Bounds? GetWorldBounds(GameObject root)
        {
            if (root == null) return null;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bool has = false;
            Bounds b = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (!has)
                {
                    b = r.bounds;
                    has = true;
                }
                else
                    b.Encapsulate(r.bounds);
            }
            return has ? b : null;
        }

        void TerraceTerrainUnderBuilding(GameObject building, BuildingDefinition definition)
        {
            if (building == null || definition == null) return;
            Terrain terrain = TerrainUtility.ResolveTerrainAt(building.transform.position);
            if (terrain == null || terrain.terrainData == null) return;

            TerrainData td = terrain.terrainData;
            Vector3 terrainPos = terrain.transform.position;
            Vector3 size = td.size;

            float footprint = GetFootprintRadius(definition) * ResolveTerraceFootprintMultiplier();
            float blend = ResolveTerraceBlendWidth();
            float outer = Mathf.Max(0.1f, footprint + blend);

            Vector3 c = building.transform.position;
            if (!TerrainUtility.TrySampleTerrainWorldY(c, out float centerY))
                return;

            float targetWorldY = centerY + definition.terrainYOffset + globalYOffset;
            float target01 = Mathf.Clamp01((targetWorldY - terrainPos.y) / Mathf.Max(0.01f, size.y));

            int res = td.heightmapResolution;

            int xMin = WorldToHeightmapX(td, terrainPos, c.x - outer);
            int xMax = WorldToHeightmapX(td, terrainPos, c.x + outer);
            int zMin = WorldToHeightmapZ(td, terrainPos, c.z - outer);
            int zMax = WorldToHeightmapZ(td, terrainPos, c.z + outer);

            int w = Mathf.Clamp(xMax - xMin + 1, 1, res);
            int h = Mathf.Clamp(zMax - zMin + 1, 1, res);

            float[,] heights = td.GetHeights(xMin, zMin, w, h);

            float invSizeX = 1f / Mathf.Max(0.01f, size.x);
            float invSizeZ = 1f / Mathf.Max(0.01f, size.z);

            float innerR = Mathf.Max(0.1f, footprint);
            float outerR = Mathf.Max(innerR + 0.01f, footprint + blend);

            for (int zi = 0; zi < h; zi++)
            {
                float worldZ = HeightmapToWorldZ(td, terrainPos, zMin + zi);
                for (int xi = 0; xi < w; xi++)
                {
                    float worldX = HeightmapToWorldX(td, terrainPos, xMin + xi);
                    float dx = worldX - c.x;
                    float dz = worldZ - c.z;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > outerR) continue;

                    float t = d <= innerR ? 1f : 1f - Mathf.Clamp01((d - innerR) / Mathf.Max(0.01f, outerR - innerR));
                    // Smoothstep for nicer edge.
                    t = t * t * (3f - 2f * t);

                    float cur = heights[zi, xi];
                    heights[zi, xi] = Mathf.Lerp(cur, target01, t);
                }
            }

            td.SetHeightsDelayLOD(xMin, zMin, heights);
            td.SyncHeightmap();
        }

        static int WorldToHeightmapX(TerrainData td, Vector3 terrainPos, float worldX)
        {
            float nx = (worldX - terrainPos.x) / Mathf.Max(0.01f, td.size.x);
            int res = td.heightmapResolution;
            return Mathf.Clamp(Mathf.RoundToInt(nx * (res - 1)), 0, res - 1);
        }

        static int WorldToHeightmapZ(TerrainData td, Vector3 terrainPos, float worldZ)
        {
            float nz = (worldZ - terrainPos.z) / Mathf.Max(0.01f, td.size.z);
            int res = td.heightmapResolution;
            return Mathf.Clamp(Mathf.RoundToInt(nz * (res - 1)), 0, res - 1);
        }

        static float HeightmapToWorldX(TerrainData td, Vector3 terrainPos, int hx)
        {
            int res = td.heightmapResolution;
            float nx = hx / (float)Mathf.Max(1, res - 1);
            return terrainPos.x + nx * td.size.x;
        }

        static float HeightmapToWorldZ(TerrainData td, Vector3 terrainPos, int hz)
        {
            int res = td.heightmapResolution;
            float nz = hz / (float)Mathf.Max(1, res - 1);
            return terrainPos.z + nz * td.size.z;
        }

        float ResolveMaxSlopeAngleDegrees()
        {
            if (overrideTerrainControls)
                return maxSlopeAngleDegreesOverride;
            return template != null ? template.maxSlopeAngleDegrees : 12f;
        }

        float ResolveFlatSpotSearchRadius()
        {
            if (overrideTerrainControls)
                return flatSpotSearchRadiusOverride;
            return template != null ? template.flatSpotSearchRadius : 0f;
        }

        bool ResolveEnableTerracing()
        {
            if (overrideTerrainControls)
                return enableTerracingOverride;
            return template != null && template.enableTerracing;
        }

        float ResolveTerraceFootprintMultiplier()
        {
            if (overrideTerrainControls)
                return terraceFootprintMultiplierOverride;
            return template != null ? template.terraceFootprintMultiplier : 0.95f;
        }

        float ResolveTerraceBlendWidth()
        {
            if (overrideTerrainControls)
                return terraceBlendWidthOverride;
            return template != null ? template.terraceBlendWidth : 6f;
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
                    Vector3 ls = mf.transform.lossyScale;
                    obs.size = Vector3.Scale(b.size, ls);
                    obs.center = Vector3.Scale(b.center, ls);
                    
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
                    Vector3 ls = smr.transform.lossyScale;
                    obs.size = Vector3.Scale(b.size, ls);
                    obs.center = Vector3.Scale(b.center, ls);
                    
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
