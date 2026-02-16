using System.Collections.Generic;
using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// Central manager for village simulation. Provides easy setup and debugging.
    /// 
    /// QUICK START:
    /// 1. Add this to an empty GameObject in your scene
    /// 2. Click "Create Default Setup" in inspector to create TimeSystem
    /// 3. Add your Location components to buildings
    /// 4. Add NPCIdentity components to villagers
    /// 5. Assign homes and workplaces in NPC inspectors
    /// 6. Press Play!
    /// 
    /// DEBUGGING:
    /// - Use the inspector buttons to speed up time, trigger ticks, etc.
    /// - Watch the "Village Status" in inspector for overview
    /// - Enable EventBus logging to see all events
    /// </summary>
    public class VillageManager : MonoBehaviour
    {
        // ============================================
        // SINGLETON
        // ============================================

        public static VillageManager Instance { get; private set; }

        // ============================================
        // SETTINGS
        // ============================================

        [Header("Setup")]
        [Tooltip("Auto-find all NPCs and Locations on start")]
        public bool autoRegisterOnStart = true;

        [Tooltip("Enable detailed event logging")]
        public bool enableEventLogging = false;

        [Header("Prefabs (Optional)")]
        [Tooltip("Prefab for spawning new NPCs")]
        public GameObject npcPrefab;

        [Header("Registered Entities (Auto-populated)")]
        [SerializeField] private List<NPCIdentity> _npcs = new List<NPCIdentity>();
        [SerializeField] private List<Location> _locations = new List<Location>();

        [Header("Village Status (Read Only)")]
        [SerializeField] private string _currentTime;
        [SerializeField] private int _totalNPCs;
        [SerializeField] private int _aliveNPCs;
        [SerializeField] private int _workingNPCs;
        [SerializeField] private int _sleepingNPCs;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public IReadOnlyList<NPCIdentity> NPCs => _npcs;
        public IReadOnlyList<Location> Locations => _locations;

        public int TotalNPCs => _npcs.Count;
        public int AliveNPCs => _aliveNPCs;

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[VillageManager] Duplicate found. Destroying.");
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EventBus.SetLogging(enableEventLogging);
        }

        void Start()
        {
            if (autoRegisterOnStart)
            {
                RefreshEntityLists();
            }

            // Ensure TimeSystem exists
            if (TimeSystem.Instance == null)
            {
                Debug.LogWarning("[VillageManager] No TimeSystem found. Creating one.");
                CreateTimeSystem();
            }
        }

        void Update()
        {
            UpdateStatusDisplay();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnValidate()
        {
            EventBus.SetLogging(enableEventLogging);
        }

        // ============================================
        // STATUS DISPLAY
        // ============================================

        private void UpdateStatusDisplay()
        {
            if (TimeSystem.Instance != null)
            {
                _currentTime = TimeSystem.Instance.TimeString;
            }

            _totalNPCs = _npcs.Count;
            _aliveNPCs = 0;
            _workingNPCs = 0;
            _sleepingNPCs = 0;

            foreach (var npc in _npcs)
            {
                if (npc == null) continue;
                if (!npc.IsDead) _aliveNPCs++;
                if (npc.IsWorking) _workingNPCs++;
                if (npc.IsSleeping) _sleepingNPCs++;
            }
        }

        // ============================================
        // REGISTRATION
        // ============================================

        /// <summary>
        /// Find and register all NPCs and Locations in the scene.
        /// </summary>
        public void RefreshEntityLists()
        {
            _npcs.Clear();
            _npcs.AddRange(FindObjectsOfType<NPCIdentity>());

            _locations.Clear();
            _locations.AddRange(FindObjectsOfType<Location>());

            Debug.Log($"[VillageManager] Found {_npcs.Count} NPCs and {_locations.Count} locations");
        }

        /// <summary>
        /// Register a new NPC (call when spawning NPCs at runtime).
        /// </summary>
        public void RegisterNPC(NPCIdentity npc)
        {
            if (!_npcs.Contains(npc))
                _npcs.Add(npc);
        }

        /// <summary>
        /// Unregister an NPC (call when NPC is destroyed).
        /// </summary>
        public void UnregisterNPC(NPCIdentity npc)
        {
            _npcs.Remove(npc);
        }

        /// <summary>
        /// Register a new Location.
        /// </summary>
        public void RegisterLocation(Location location)
        {
            if (!_locations.Contains(location))
                _locations.Add(location);
        }

        // ============================================
        // QUERIES
        // ============================================

        /// <summary>
        /// Find locations of a specific type.
        /// </summary>
        public List<Location> GetLocationsByType(LocationType type)
        {
            List<Location> result = new List<Location>();
            foreach (var loc in _locations)
            {
                if (loc.locationType == type)
                    result.Add(loc);
            }
            return result;
        }

        /// <summary>
        /// Find an available location of a type (has space, is open).
        /// </summary>
        public Location FindAvailableLocation(LocationType type)
        {
            foreach (var loc in _locations)
            {
                if (loc.locationType == type && loc.IsOpen && loc.HasSpace)
                    return loc;
            }
            return null;
        }

        /// <summary>
        /// Find NPCs at a specific location.
        /// </summary>
        public List<NPCIdentity> GetNPCsAtLocation(Location location)
        {
            List<NPCIdentity> result = new List<NPCIdentity>();
            foreach (var npc in _npcs)
            {
                if (npc.CurrentLocation == location)
                    result.Add(npc);
            }
            return result;
        }

        /// <summary>
        /// Find NPCs of a specific archetype.
        /// </summary>
        public List<NPCIdentity> GetNPCsByArchetype(NPCArchetype archetype)
        {
            List<NPCIdentity> result = new List<NPCIdentity>();
            foreach (var npc in _npcs)
            {
                if (npc.archetype == archetype && !npc.IsDead)
                    result.Add(npc);
            }
            return result;
        }

        // ============================================
        // SPAWNING
        // ============================================

        /// <summary>
        /// Spawn a new NPC at a location.
        /// </summary>
        public NPCIdentity SpawnNPC(string name, NPCArchetype archetype, Location home, Location workplace = null)
        {
            GameObject prefab = npcPrefab;
            if (prefab == null)
            {
                // Create a simple NPC object
                prefab = new GameObject("NPC");
                prefab.AddComponent<NPCIdentity>();
                // NPCIdentity has RequireComponent for the other scripts
            }

            Vector3 spawnPos = home != null ? home.transform.position : Vector3.zero;
            GameObject npcObj = Instantiate(prefab, spawnPos, Quaternion.identity);
            npcObj.name = $"NPC_{name}";

            NPCIdentity npc = npcObj.GetComponent<NPCIdentity>();
            npc.npcName = name;
            npc.archetype = archetype;
            npc.home = home;
            npc.workplace = workplace;

            if (home != null)
            {
                npc.TeleportTo(home);
            }

            RegisterNPC(npc);

            Debug.Log($"[VillageManager] Spawned NPC: {name} ({archetype})");
            return npc;
        }

        // ============================================
        // SETUP HELPERS (Inspector Buttons)
        // ============================================

        /// <summary>
        /// Create TimeSystem if it doesn't exist.
        /// </summary>
        public void CreateTimeSystem()
        {
            if (TimeSystem.Instance != null)
            {
                Debug.Log("[VillageManager] TimeSystem already exists");
                return;
            }

            GameObject timeObj = new GameObject("TimeSystem");
            timeObj.AddComponent<TimeSystem>();
            Debug.Log("[VillageManager] Created TimeSystem");
        }

        // ============================================
        // DEBUG CONTROLS
        // ============================================

        /// <summary>
        /// Skip forward by a number of hours.
        /// </summary>
        public void DebugSkipHours(int hours)
        {
            if (TimeSystem.Instance != null)
            {
                TimeSystem.Instance.SkipHours(hours);
            }
        }

        /// <summary>
        /// Skip forward by a number of days.
        /// </summary>
        public void DebugSkipDays(int days)
        {
            if (TimeSystem.Instance != null)
            {
                TimeSystem.Instance.SkipDays(days);
            }
        }

        /// <summary>
        /// Force a single tick.
        /// </summary>
        public void DebugForceTick()
        {
            if (TimeSystem.Instance != null)
            {
                TimeSystem.Instance.ForceTick();
            }
        }

        /// <summary>
        /// Restore all NPC needs to full.
        /// </summary>
        public void DebugRestoreAllNeeds()
        {
            foreach (var npc in _npcs)
            {
                if (npc != null && !npc.IsDead)
                {
                    npc.Needs.RestoreAll();
                }
            }
            Debug.Log("[VillageManager] Restored all NPC needs");
        }

        /// <summary>
        /// Log status of all NPCs.
        /// </summary>
        public void DebugLogAllNPCs()
        {
            Debug.Log($"=== NPC STATUS ({_currentTime}) ===");
            foreach (var npc in _npcs)
            {
                if (npc != null)
                {
                    Debug.Log(npc.GetStatusSummary());
                }
            }
        }

        /// <summary>
        /// Toggle simulation pause.
        /// </summary>
        public void DebugTogglePause()
        {
            if (TimeSystem.Instance != null)
            {
                TimeSystem.Instance.TogglePause();
            }
        }
    }
}
