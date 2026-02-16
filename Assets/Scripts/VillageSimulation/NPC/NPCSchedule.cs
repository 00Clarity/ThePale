using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// Manages an NPC's daily schedule and makes decisions about what to do.
    /// 
    /// PRIORITY ORDER:
    /// 1. Critical needs (energy/hunger below threshold)
    /// 2. Schedule-based behavior (work, sleep, etc.)
    /// 3. Idle behavior
    /// 
    /// SCHEDULE:
    /// - 06:00-08:00: Morning (wake up, at home)
    /// - 08:00-17:00: Work hours (at workplace)
    /// - 17:00-21:00: Evening (free time, tavern, home)
    /// - 21:00-06:00: Night (sleep at home)
    /// </summary>
    public class NPCSchedule : MonoBehaviour
    {
        // ============================================
        // SCHEDULE SETTINGS (Editable in Inspector)
        // ============================================

        [Header("Work Schedule")]
        [Tooltip("Hour work starts")]
        [Range(0, 23)]
        public int workStartHour = 8;

        [Tooltip("Hour work ends")]
        [Range(0, 23)]
        public int workEndHour = 17;

        [Header("Sleep Schedule")]
        [Tooltip("Hour NPC goes to sleep")]
        [Range(0, 23)]
        public int sleepHour = 21;

        [Tooltip("Hour NPC wakes up")]
        [Range(0, 23)]
        public int wakeHour = 6;

        [Header("Behavior Settings")]
        [Tooltip("Does this NPC work?")]
        public bool hasJob = true;

        [Tooltip("Does this NPC visit the tavern in the evening?")]
        public bool visitsTavern = true;

        [Tooltip("Chance to go to tavern vs stay home in evening (0-1)")]
        [Range(0, 1)]
        public float tavernChance = 0.3f;

        [Header("Debug")]
        [SerializeField] private SchedulePhase _currentPhase;
        [SerializeField] private string _lastDecision;

        // ============================================
        // COMPONENT REFERENCES
        // ============================================

        private NPCIdentity identity;
        private NPCNeeds needs;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public SchedulePhase CurrentPhase => _currentPhase;

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void Awake()
        {
            identity = GetComponent<NPCIdentity>();
            needs = GetComponent<NPCNeeds>();
        }

        void OnEnable()
        {
            EventBus.Subscribe<TickEvent>(OnTick);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<TickEvent>(OnTick);
        }

        // ============================================
        // TICK PROCESSING
        // ============================================

        private void OnTick(TickEvent evt)
        {
            if (identity.IsDead) return;
            if (identity.IsMoving) return; // Don't interrupt movement

            // Update phase
            _currentPhase = DeterminePhase(evt.hour);

            // Make decision
            MakeDecision(evt.hour);
        }

        private SchedulePhase DeterminePhase(float hour)
        {
            int h = Mathf.FloorToInt(hour);

            if (h >= sleepHour || h < wakeHour)
                return SchedulePhase.Night;
            if (h >= wakeHour && h < workStartHour)
                return SchedulePhase.Morning;
            if (h >= workStartHour && h < workEndHour)
                return SchedulePhase.Work;
            if (h >= workEndHour && h < sleepHour)
                return SchedulePhase.Evening;

            return SchedulePhase.Morning;
        }

        private void MakeDecision(float hour)
        {
            // PRIORITY 1: Critical needs override everything
            if (needs.IsEnergyCritical)
            {
                DecideToSleep("CRITICAL: Energy depleted");
                return;
            }

            if (needs.IsHungerCritical)
            {
                DecideToEat("CRITICAL: Hunger depleted");
                return;
            }

            // PRIORITY 2: Schedule-based behavior
            switch (_currentPhase)
            {
                case SchedulePhase.Night:
                    DecideNightBehavior();
                    break;

                case SchedulePhase.Morning:
                    DecideMorningBehavior();
                    break;

                case SchedulePhase.Work:
                    DecideWorkBehavior();
                    break;

                case SchedulePhase.Evening:
                    DecideEveningBehavior();
                    break;
            }
        }

        // ============================================
        // PHASE-SPECIFIC DECISIONS
        // ============================================

        private void DecideNightBehavior()
        {
            // Should be sleeping at home
            if (identity.CurrentLocation != identity.home)
            {
                identity.GoTo(identity.home, NPCState.Sleeping);
                _lastDecision = "Going home to sleep";
            }
            else if (!identity.IsSleeping)
            {
                identity.CurrentState = NPCState.Sleeping;
                _lastDecision = "Going to sleep";
            }
        }

        private void DecideMorningBehavior()
        {
            // Wake up, stay at home
            if (identity.IsSleeping)
            {
                identity.CurrentState = NPCState.Idle;
                _lastDecision = "Waking up";
            }

            // Low hunger? Eat breakfast
            if (needs.IsHungerLow)
            {
                DecideToEat("Eating breakfast");
            }

            // Make sure we're at home
            if (identity.CurrentLocation != identity.home)
            {
                identity.GoTo(identity.home, NPCState.Idle);
                _lastDecision = "Returning home (morning)";
            }
        }

        private void DecideWorkBehavior()
        {
            if (!hasJob || identity.workplace == null)
            {
                // No job, just idle at home
                if (identity.CurrentLocation != identity.home)
                {
                    identity.GoTo(identity.home, NPCState.Idle);
                    _lastDecision = "No job, staying home";
                }
                return;
            }

            // Should be at workplace, working
            if (identity.CurrentLocation != identity.workplace)
            {
                identity.GoTo(identity.workplace, NPCState.Working);
                _lastDecision = "Going to work";
            }
            else if (!identity.IsWorking)
            {
                identity.CurrentState = NPCState.Working;
                _lastDecision = "Starting work";
            }
        }

        private void DecideEveningBehavior()
        {
            // Stop working
            if (identity.IsWorking)
            {
                identity.CurrentState = NPCState.Idle;
                _lastDecision = "Finished work";
            }

            // Decide: tavern or home?
            if (identity.CurrentLocation == identity.workplace)
            {
                // Just finished work, make a choice
                if (visitsTavern && Random.value < tavernChance)
                {
                    // Find tavern (TODO: location registry)
                    Location tavern = FindTavern();
                    if (tavern != null)
                    {
                        identity.GoTo(tavern, NPCState.Socializing);
                        _lastDecision = "Going to tavern";
                        return;
                    }
                }

                // Go home
                identity.GoTo(identity.home, NPCState.Idle);
                _lastDecision = "Going home for evening";
            }

            // Eat dinner if hungry
            if (needs.IsHungerLow && identity.CurrentLocation == identity.home)
            {
                DecideToEat("Eating dinner");
            }
        }

        // ============================================
        // NEED-BASED DECISIONS
        // ============================================

        private void DecideToSleep(string reason)
        {
            if (identity.home != null)
            {
                identity.GoTo(identity.home, NPCState.Sleeping);
            }
            else
            {
                // Homeless - sleep where you are
                identity.CurrentState = NPCState.Sleeping;
            }
            _lastDecision = reason;
        }

        private void DecideToEat(string reason)
        {
            // For now, just eat immediately (economy system will intercept later)
            EventBus.Publish(new NPCWantsToEatEvent
            {
                npc = identity,
                hungerDeficit = 100f - needs.Hunger
            });

            // Temp: directly restore hunger (economy system should handle this)
            needs.Eat();
            _lastDecision = reason;
        }

        // ============================================
        // HELPERS
        // ============================================

        private Location FindTavern()
        {
            // Simple search - TODO: replace with location registry
            foreach (var loc in FindObjectsOfType<Location>())
            {
                if (loc.locationType == LocationType.Tavern && loc.IsOpen && loc.HasSpace)
                    return loc;
            }
            return null;
        }

        /// <summary>
        /// Get expected location for a given hour.
        /// Useful for planning and debugging.
        /// </summary>
        public Location GetExpectedLocation(float hour)
        {
            SchedulePhase phase = DeterminePhase(hour);
            
            return phase switch
            {
                SchedulePhase.Night => identity.home,
                SchedulePhase.Morning => identity.home,
                SchedulePhase.Work => hasJob ? identity.workplace : identity.home,
                SchedulePhase.Evening => identity.home, // Simplified
                _ => identity.home
            };
        }
    }

    // ============================================
    // SCHEDULE PHASE ENUM
    // ============================================

    public enum SchedulePhase
    {
        Morning,    // 06:00 - 08:00
        Work,       // 08:00 - 17:00
        Evening,    // 17:00 - 21:00
        Night       // 21:00 - 06:00
    }
}
