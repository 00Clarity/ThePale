using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// Core identity and data for an NPC. This is the "hub" component that
    /// other NPC components reference.
    /// 
    /// SETUP:
    /// 1. Add this to your NPC GameObject
    /// 2. Add NPCNeeds, NPCSchedule, NPCMovement components
    /// 3. Assign home and workplace locations in inspector
    /// 4. The NPC will start simulating when play begins
    /// 
    /// ARCHITECTURE:
    /// NPCIdentity holds data and coordinates other components.
    /// NPCNeeds manages hunger/energy.
    /// NPCSchedule decides what to do when.
    /// NPCMovement handles pathfinding.
    /// </summary>
    [RequireComponent(typeof(NPCNeeds))]
    [RequireComponent(typeof(NPCSchedule))]
    [RequireComponent(typeof(NPCMovement))]
    public class NPCIdentity : MonoBehaviour
    {
        // ============================================
        // IDENTITY (Editable in Inspector)
        // ============================================

        [Header("Identity")]
        [Tooltip("Display name for this NPC")]
        public string npcName = "Villager";

        [Tooltip("What role does this NPC have?")]
        public NPCArchetype archetype = NPCArchetype.Villager;

        [Tooltip("NPC's age in years. Affects lifespan.")]
        [Range(18, 80)]
        public int age = 30;

        [Header("Assigned Locations")]
        [Tooltip("Where this NPC lives. They sleep and recover here.")]
        public Location home;

        [Tooltip("Where this NPC works. They go here during work hours.")]
        public Location workplace;

        [Header("Current State (Read Only)")]
        [SerializeField] private NPCState _currentState = NPCState.Idle;
        [SerializeField] private Location _currentLocation;
        [SerializeField] private Location _targetLocation;
        [SerializeField] private bool _isDead = false;

        // ============================================
        // COMPONENT REFERENCES
        // ============================================

        public NPCNeeds Needs { get; private set; }
        public NPCSchedule Schedule { get; private set; }
        public NPCMovement Movement { get; private set; }

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public NPCState CurrentState
        {
            get => _currentState;
            set
            {
                if (_currentState != value)
                {
                    var previous = _currentState;
                    _currentState = value;
                    OnStateChanged(previous, value);
                }
            }
        }

        public Location CurrentLocation
        {
            get => _currentLocation;
            set => _currentLocation = value;
        }

        public Location TargetLocation
        {
            get => _targetLocation;
            set => _targetLocation = value;
        }

        public bool IsDead => _isDead;
        public bool IsMoving => _currentState == NPCState.Walking;
        public bool IsSleeping => _currentState == NPCState.Sleeping;
        public bool IsWorking => _currentState == NPCState.Working;

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void Awake()
        {
            Needs = GetComponent<NPCNeeds>();
            Schedule = GetComponent<NPCSchedule>();
            Movement = GetComponent<NPCMovement>();
        }

        void Start()
        {
            // Start at home if assigned
            if (home != null && _currentLocation == null)
            {
                TeleportTo(home);
            }

            // Generate name if empty
            if (string.IsNullOrEmpty(npcName))
            {
                npcName = GenerateRandomName();
            }
        }

        // ============================================
        // STATE MANAGEMENT
        // ============================================

        private void OnStateChanged(NPCState previous, NPCState newState)
        {
            EventBus.Publish(new NPCStateChangedEvent
            {
                npc = this,
                previousState = previous,
                newState = newState
            });

            // Handle work tracking
            if (previous == NPCState.Working && newState != NPCState.Working)
            {
                EventBus.Publish(new NPCStoppedWorkingEvent
                {
                    npc = this,
                    workplace = _currentLocation,
                    hoursWorked = 0 // TODO: Track actual hours
                });
            }

            if (newState == NPCState.Working && previous != NPCState.Working)
            {
                EventBus.Publish(new NPCStartedWorkingEvent
                {
                    npc = this,
                    workplace = _currentLocation
                });
            }
        }

        // ============================================
        // MOVEMENT
        // ============================================

        /// <summary>
        /// Tell NPC to go to a location. They will walk there and change state on arrival.
        /// </summary>
        public void GoTo(Location location, NPCState stateOnArrival = NPCState.Idle)
        {
            if (location == null)
            {
                Debug.LogWarning($"[{npcName}] Tried to go to null location");
                return;
            }

            if (_isDead) return;

            // Already there?
            if (_currentLocation == location)
            {
                CurrentState = stateOnArrival;
                return;
            }

            _targetLocation = location;
            CurrentState = NPCState.Walking;

            Transform spot = location.GetAvailableSpot();
            Movement.SetDestination(spot.position, () => OnArrivedAtLocation(location, stateOnArrival));
        }

        /// <summary>
        /// Instantly teleport NPC to a location. Use for initialization or special cases.
        /// </summary>
        public void TeleportTo(Location location)
        {
            if (location == null) return;

            // Leave current location
            _currentLocation?.Exit(this);

            // Move instantly
            Transform spot = location.GetAvailableSpot();
            transform.position = spot.position;

            // Enter new location
            _currentLocation = location;
            _currentLocation.Enter(this);
            _targetLocation = null;
        }

        private void OnArrivedAtLocation(Location location, NPCState stateOnArrival)
        {
            // Leave old location
            _currentLocation?.Exit(this);

            // Enter new location
            _currentLocation = location;
            _currentLocation.Enter(this);
            _targetLocation = null;

            // Change state
            CurrentState = stateOnArrival;

            Debug.Log($"[{npcName}] Arrived at {location.locationName}, now {stateOnArrival}");
        }

        /// <summary>
        /// Colony / player order: change job site. Schedule uses it on the next work block; does not teleport.
        /// </summary>
        public bool AssignWorkplace(Location newWorkplace)
        {
            if (_isDead || newWorkplace == null)
                return false;

            Location prev = workplace;
            workplace = newWorkplace;
            if (Schedule != null)
                Schedule.hasJob = true;

            EventBus.Publish(new NPCWorkplaceReassignedEvent
            {
                npc = this,
                previousWorkplace = prev,
                newWorkplace = newWorkplace
            });

            Debug.Log($"[{npcName}] Workplace set to {newWorkplace.locationName}");
            return true;
        }

        // ============================================
        // DEATH
        // ============================================

        /// <summary>
        /// Kill this NPC.
        /// </summary>
        public void Die(DeathCause cause)
        {
            if (_isDead) return;

            _isDead = true;
            CurrentState = NPCState.Dead;

            // Leave current location
            _currentLocation?.Exit(this);

            EventBus.Publish(new NPCDiedEvent
            {
                npc = this,
                cause = cause,
                deathPosition = transform.position
            });

            Debug.Log($"[{npcName}] Died of {cause} at {transform.position}");

            // TODO: Create corpse, disable AI, etc.
            // For now, just disable
            gameObject.SetActive(false);
        }

        // ============================================
        // UTILITY
        // ============================================

        private string GenerateRandomName()
        {
            string[] firstNames = { "Aldric", "Bran", "Cedric", "Dorian", "Edwin", 
                                    "Fiona", "Greta", "Helena", "Iris", "Julia" };
            return firstNames[Random.Range(0, firstNames.Length)];
        }

        /// <summary>
        /// Get a summary of NPC's current state for debugging.
        /// </summary>
        public string GetStatusSummary()
        {
            string locationStr = _currentLocation != null ? _currentLocation.locationName : "Nowhere";
            return $"{npcName} ({archetype})\n" +
                   $"State: {_currentState}\n" +
                   $"Location: {locationStr}\n" +
                   $"Hunger: {Needs.Hunger:F0} Energy: {Needs.Energy:F0}";
        }
    }

    // ============================================
    // ARCHETYPE ENUM
    // ============================================

    public enum NPCArchetype
    {
        Villager,
        Farmer,
        Merchant,
        Blacksmith,
        Guard,
        Innkeeper,
        Scholar,
        Beggar
    }
}
