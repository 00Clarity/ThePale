using System.Collections.Generic;
using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// A location that NPCs can visit, occupy, and interact with.
    /// Attach this to buildings, gathering spots, work areas, etc.
    /// 
    /// SETUP:
    /// 1. Add this component to your building/location GameObject
    /// 2. Set the location type and name
    /// 3. Create child GameObjects as "spots" where NPCs will stand
    /// 4. Drag those spots into the Occupant Spots array
    /// 5. NPCs will automatically use these spots when they arrive
    /// </summary>
    public class Location : MonoBehaviour
    {
        // ============================================
        // SETTINGS (Editable in Inspector)
        // ============================================

        [Header("Identity")]
        [Tooltip("Display name for this location")]
        public string locationName = "Unnamed Location";

        [Tooltip("What type of location is this?")]
        public LocationType locationType = LocationType.Misc;

        [Header("Capacity")]
        [Tooltip("Positions where NPCs will stand/sit when at this location")]
        public Transform[] occupantSpots;

        [Tooltip("Max NPCs that can be here at once. If 0, uses occupantSpots.Length")]
        public int maxOccupants = 0;

        [Header("Schedule (Optional)")]
        [Tooltip("Hour this location opens (e.g., shop opens at 8). -1 = always open")]
        [Range(-1, 23)]
        public int openHour = -1;

        [Tooltip("Hour this location closes (e.g., shop closes at 18). -1 = never closes")]
        [Range(-1, 23)]
        public int closeHour = -1;

        [Header("Debug")]
        [SerializeField] private List<NPCIdentity> _currentOccupants = new List<NPCIdentity>();
        [SerializeField] private bool _isOpen = true;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        /// <summary>
        /// Current occupants at this location.
        /// </summary>
        public IReadOnlyList<NPCIdentity> CurrentOccupants => _currentOccupants;

        /// <summary>
        /// How many NPCs are currently here.
        /// </summary>
        public int OccupantCount => _currentOccupants.Count;

        /// <summary>
        /// Maximum capacity.
        /// </summary>
        public int Capacity => maxOccupants > 0 ? maxOccupants : 
                              (occupantSpots != null ? occupantSpots.Length : 1);

        /// <summary>
        /// Is there room for another NPC?
        /// </summary>
        public bool HasSpace => OccupantCount < Capacity;

        /// <summary>
        /// Is this location currently open?
        /// </summary>
        public bool IsOpen => _isOpen;

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void OnEnable()
        {
            EventBus.Subscribe<HourChangedEvent>(OnHourChanged);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<HourChangedEvent>(OnHourChanged);
        }

        void Start()
        {
            // Initialize open state
            UpdateOpenState(TimeSystem.Instance?.CurrentHour ?? 12f);
        }

        // ============================================
        // EVENT HANDLERS
        // ============================================

        private void OnHourChanged(HourChangedEvent evt)
        {
            UpdateOpenState(evt.newHour);
        }

        private void UpdateOpenState(float currentHour)
        {
            if (openHour < 0 && closeHour < 0)
            {
                // Always open
                _isOpen = true;
                return;
            }

            int hour = Mathf.FloorToInt(currentHour);
            bool wasOpen = _isOpen;

            if (openHour >= 0 && closeHour >= 0)
            {
                // Has both open and close times
                if (closeHour > openHour)
                {
                    // Normal schedule (e.g., 8-18)
                    _isOpen = hour >= openHour && hour < closeHour;
                }
                else
                {
                    // Overnight schedule (e.g., 20-6)
                    _isOpen = hour >= openHour || hour < closeHour;
                }
            }
            else if (openHour >= 0)
            {
                // Only open time set
                _isOpen = hour >= openHour;
            }
            else if (closeHour >= 0)
            {
                // Only close time set
                _isOpen = hour < closeHour;
            }

            // Fire events on state change
            if (_isOpen && !wasOpen)
            {
                EventBus.Publish(new BuildingOpenedEvent { building = this });
            }
            else if (!_isOpen && wasOpen)
            {
                EventBus.Publish(new BuildingClosedEvent { building = this });
            }
        }

        // ============================================
        // PUBLIC METHODS
        // ============================================

        /// <summary>
        /// Get a spot for an NPC to stand at. Returns null if no spots available.
        /// </summary>
        public Transform GetAvailableSpot()
        {
            if (occupantSpots == null || occupantSpots.Length == 0)
                return transform;

            // Find first unoccupied spot
            for (int i = 0; i < occupantSpots.Length; i++)
            {
                if (i >= _currentOccupants.Count)
                    return occupantSpots[i];
            }

            // All spots taken, return last one (they'll stack)
            return occupantSpots[occupantSpots.Length - 1];
        }

        /// <summary>
        /// Get the spot assigned to a specific occupant.
        /// </summary>
        public Transform GetSpotForOccupant(NPCIdentity npc)
        {
            int index = _currentOccupants.IndexOf(npc);
            if (index < 0 || occupantSpots == null || occupantSpots.Length == 0)
                return transform;

            return occupantSpots[Mathf.Min(index, occupantSpots.Length - 1)];
        }

        /// <summary>
        /// Register an NPC arriving at this location.
        /// </summary>
        public bool Enter(NPCIdentity npc)
        {
            if (npc == null) return false;
            
            if (_currentOccupants.Contains(npc))
                return true; // Already here

            if (!HasSpace)
            {
                Debug.LogWarning($"[Location] {locationName} is full, {npc.npcName} cannot enter");
                return false;
            }

            _currentOccupants.Add(npc);
            
            EventBus.Publish(new NPCArrivedEvent
            {
                npc = npc,
                location = this
            });

            return true;
        }

        /// <summary>
        /// Register an NPC leaving this location.
        /// </summary>
        public void Exit(NPCIdentity npc)
        {
            if (npc == null) return;

            if (_currentOccupants.Remove(npc))
            {
                EventBus.Publish(new NPCLeftEvent
                {
                    npc = npc,
                    location = this
                });
            }
        }

        /// <summary>
        /// Check if a specific NPC is at this location.
        /// </summary>
        public bool Contains(NPCIdentity npc)
        {
            return _currentOccupants.Contains(npc);
        }

        /// <summary>
        /// Force all NPCs to leave (e.g., building destroyed, closing time).
        /// </summary>
        public void EvictAll()
        {
            var occupantsCopy = new List<NPCIdentity>(_currentOccupants);
            foreach (var npc in occupantsCopy)
            {
                Exit(npc);
            }
        }

        // ============================================
        // GIZMOS
        // ============================================

        void OnDrawGizmos()
        {
            // Draw location bounds
            Gizmos.color = GetGizmoColor();
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(3, 2, 3));

            // Draw spots
            if (occupantSpots != null)
            {
                Gizmos.color = Color.yellow;
                foreach (var spot in occupantSpots)
                {
                    if (spot != null)
                        Gizmos.DrawWireSphere(spot.position, 0.3f);
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            // Draw name label
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 3, locationName);
            #endif
        }

        private Color GetGizmoColor()
        {
            return locationType switch
            {
                LocationType.Home => Color.green,
                LocationType.Workplace => Color.blue,
                LocationType.Tavern => new Color(1f, 0.5f, 0f), // Orange
                LocationType.Market => Color.yellow,
                LocationType.Temple => Color.white,
                LocationType.Barracks => Color.red,
                _ => Color.gray
            };
        }
    }
}
