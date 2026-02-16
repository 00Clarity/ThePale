using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// The heartbeat of the simulation. Manages game time and fires tick events.
    /// 
    /// SETUP:
    /// 1. Add this to a GameObject in your scene (or use VillageManager which creates it)
    /// 2. Adjust tick speed and hours per tick in inspector
    /// 3. Other systems subscribe to TickEvent to update
    /// 
    /// The simulation can run at different speeds:
    /// - Normal play: ~1 tick per second
    /// - Fast forward: Many ticks per second
    /// - Death skip: Call SimulateTime() to run many ticks instantly
    /// </summary>
    public class TimeSystem : MonoBehaviour
    {
        // ============================================
        // SINGLETON
        // ============================================
        
        public static TimeSystem Instance { get; private set; }

        // ============================================
        // SETTINGS (Editable in Inspector)
        // ============================================
        
        [Header("Time Settings")]
        [Tooltip("Starting hour of day (0-24). 6 = 6:00 AM")]
        [Range(0, 24)]
        public float startingHour = 6f;

        [Tooltip("Starting day number")]
        public int startingDay = 1;

        [Header("Simulation Speed")]
        [Tooltip("How many ticks per real second during normal play")]
        [Range(0.1f, 10f)]
        public float ticksPerSecond = 1f;

        [Tooltip("How many game hours pass per tick. 0.5 = 30 game minutes per tick")]
        [Range(0.1f, 4f)]
        public float hoursPerTick = 0.5f;

        [Header("Current State (Read Only)")]
        [SerializeField] private float _currentHour;
        [SerializeField] private int _currentDay;
        [SerializeField] private int _totalTicks;
        [SerializeField] private bool _isPaused;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public float CurrentHour => _currentHour;
        public int CurrentDay => _currentDay;
        public int TotalTicks => _totalTicks;
        public bool IsPaused => _isPaused;
        
        /// <summary>
        /// Returns time as a formatted string like "Day 3, 14:30"
        /// </summary>
        public string TimeString
        {
            get
            {
                int hours = Mathf.FloorToInt(_currentHour);
                int minutes = Mathf.FloorToInt((_currentHour - hours) * 60);
                return $"Day {_currentDay}, {hours:00}:{minutes:00}";
            }
        }

        /// <summary>
        /// Returns true if it's currently night (21:00 - 06:00)
        /// </summary>
        public bool IsNight => _currentHour >= 21f || _currentHour < 6f;

        // ============================================
        // PRIVATE
        // ============================================

        private float tickTimer;
        private int lastHourBroadcast = -1;

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void Awake()
        {
            // Singleton setup
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[TimeSystem] Duplicate TimeSystem found. Destroying this one.");
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Initialize time
            _currentHour = startingHour;
            _currentDay = startingDay;
            _totalTicks = 0;
            lastHourBroadcast = Mathf.FloorToInt(startingHour);
        }

        void Update()
        {
            if (_isPaused) return;

            tickTimer += Time.deltaTime;
            float tickInterval = 1f / ticksPerSecond;

            if (tickTimer >= tickInterval)
            {
                tickTimer -= tickInterval;
                ExecuteTick();
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ============================================
        // CORE TICK LOGIC
        // ============================================

        private void ExecuteTick()
        {
            float previousHour = _currentHour;
            int previousDay = _currentDay;

            // Advance time
            _currentHour += hoursPerTick;
            _totalTicks++;

            // Handle day rollover
            if (_currentHour >= 24f)
            {
                _currentHour -= 24f;
                _currentDay++;
                
                EventBus.Publish(new DayChangedEvent
                {
                    previousDay = previousDay,
                    newDay = _currentDay
                });
            }

            // Check for hour change
            int currentHourInt = Mathf.FloorToInt(_currentHour);
            if (currentHourInt != lastHourBroadcast)
            {
                EventBus.Publish(new HourChangedEvent
                {
                    previousHour = lastHourBroadcast,
                    newHour = currentHourInt,
                    day = _currentDay
                });
                lastHourBroadcast = currentHourInt;
            }

            // Main tick event - this is what most systems subscribe to
            EventBus.Publish(new TickEvent
            {
                hour = _currentHour,
                day = _currentDay,
                tick = _totalTicks
            });
        }

        // ============================================
        // PUBLIC METHODS
        // ============================================

        /// <summary>
        /// Pause the simulation. Time stops, no ticks fire.
        /// </summary>
        public void Pause()
        {
            _isPaused = true;
            Debug.Log("[TimeSystem] Simulation paused");
        }

        /// <summary>
        /// Resume the simulation.
        /// </summary>
        public void Resume()
        {
            _isPaused = false;
            Debug.Log("[TimeSystem] Simulation resumed");
        }

        /// <summary>
        /// Toggle pause state.
        /// </summary>
        public void TogglePause()
        {
            if (_isPaused) Resume();
            else Pause();
        }

        /// <summary>
        /// Run multiple ticks instantly. Use for death time-skip.
        /// </summary>
        /// <param name="tickCount">Number of ticks to simulate</param>
        public void SimulateTime(int tickCount)
        {
            Debug.Log($"[TimeSystem] Simulating {tickCount} ticks...");
            
            for (int i = 0; i < tickCount; i++)
            {
                ExecuteTick();
            }
            
            Debug.Log($"[TimeSystem] Simulation complete. Now: {TimeString}");
        }

        /// <summary>
        /// Skip forward by a number of game hours.
        /// </summary>
        public void SkipHours(float hours)
        {
            int ticksNeeded = Mathf.CeilToInt(hours / hoursPerTick);
            SimulateTime(ticksNeeded);
        }

        /// <summary>
        /// Skip forward by a number of days.
        /// </summary>
        public void SkipDays(int days)
        {
            SkipHours(days * 24f);
        }

        /// <summary>
        /// Set simulation speed multiplier. 1 = normal, 2 = double speed, etc.
        /// </summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            ticksPerSecond = Mathf.Clamp(multiplier, 0.1f, 100f);
        }

        /// <summary>
        /// Force a manual tick. Useful for testing.
        /// </summary>
        public void ForceTick()
        {
            ExecuteTick();
        }
    }
}
