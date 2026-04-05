using UnityEngine;

namespace ThePale.Core
{
    // ============================================
    // TIME EVENTS
    // ============================================
    
    /// <summary>
    /// Fired every simulation tick. This is the heartbeat of the simulation.
    /// Subscribe to this to update your system each tick.
    /// </summary>
    public struct TickEvent
    {
        public float hour;      // Current hour (0-24)
        public int day;         // Current day
        public int tick;        // Total ticks since start
    }

    /// <summary>
    /// Fired when the hour changes (integer hour boundary crossed).
    /// Useful for schedule-based systems.
    /// </summary>
    public struct HourChangedEvent
    {
        public int previousHour;
        public int newHour;
        public int day;
    }

    /// <summary>
    /// Fired when a new day begins.
    /// Useful for daily resets, restocking, etc.
    /// </summary>
    public struct DayChangedEvent
    {
        public int previousDay;
        public int newDay;
    }

    // ============================================
    // NPC EVENTS
    // ============================================

    /// <summary>
    /// Fired when an NPC arrives at a location.
    /// </summary>
    public struct NPCArrivedEvent
    {
        public NPCIdentity npc;
        public Location location;
    }

    /// <summary>
    /// Fired when an NPC leaves a location.
    /// </summary>
    public struct NPCLeftEvent
    {
        public NPCIdentity npc;
        public Location location;
    }

    /// <summary>
    /// Fired when an NPC's need becomes critical (below threshold).
    /// Other systems can respond (e.g., economy provides food).
    /// </summary>
    public struct NPCNeedCriticalEvent
    {
        public NPCIdentity npc;
        public NeedType need;
        public float currentValue;
    }

    /// <summary>
    /// Fired when an NPC changes state (e.g., starts working, goes to sleep).
    /// </summary>
    public struct NPCStateChangedEvent
    {
        public NPCIdentity npc;
        public NPCState previousState;
        public NPCState newState;
    }

    /// <summary>
    /// Fired when an NPC dies.
    /// </summary>
    public struct NPCDiedEvent
    {
        public NPCIdentity npc;
        public DeathCause cause;
        public Vector3 deathPosition;
    }

    /// <summary>
    /// Fired when an NPC wants to eat. Economy system can intercept.
    /// </summary>
    public struct NPCWantsToEatEvent
    {
        public NPCIdentity npc;
        public float hungerDeficit; // How much they need
    }

    /// <summary>
    /// Fired when an NPC wants to sleep.
    /// </summary>
    public struct NPCWantsToSleepEvent
    {
        public NPCIdentity npc;
        public Location preferredLocation; // Usually home
    }

    /// <summary>
    /// Fired when an NPC starts working.
    /// Economy/production systems can track this.
    /// </summary>
    public struct NPCStartedWorkingEvent
    {
        public NPCIdentity npc;
        public Location workplace;
    }

    /// <summary>
    /// Fired when an NPC stops working.
    /// </summary>
    public struct NPCStoppedWorkingEvent
    {
        public NPCIdentity npc;
        public Location workplace;
        public float hoursWorked;
    }

    // ============================================
    // SETTLEMENT EVENTS
    // ============================================

    /// <summary>
    /// Fired when a building opens for the day.
    /// </summary>
    public struct BuildingOpenedEvent
    {
        public Location building;
    }

    /// <summary>
    /// Fired when a building closes for the day.
    /// </summary>
    public struct BuildingClosedEvent
    {
        public Location building;
    }

    /// <summary>
    /// Player placed a structure via colony orders (resources already deducted).
    /// </summary>
    public struct ColonyStructurePlacedEvent
    {
        public GameObject buildingRoot;
        public string definitionName;
        public Vector3 worldPosition;
    }

    /// <summary>
    /// Player or system reassigned an NPC's workplace.
    /// </summary>
    public struct NPCWorkplaceReassignedEvent
    {
        public NPCIdentity npc;
        public Location previousWorkplace;
        public Location newWorkplace;
    }

    // ============================================
    // ENUMS
    // ============================================

    public enum NeedType
    {
        Hunger,
        Energy,
        Gold,
        Social
    }

    public enum NPCState
    {
        Idle,
        Walking,
        Working,
        Sleeping,
        Eating,
        Socializing,
        Fleeing,
        Dead
    }

    public enum DeathCause
    {
        Starvation,
        Exhaustion,
        Violence,
        OldAge,
        Unknown
    }

    public enum LocationType
    {
        Home,
        Workplace,
        Tavern,
        Market,
        Well,
        Field,
        Temple,
        Barracks,
        Misc
    }
}
