using UnityEngine;

namespace ThePale.Core
{
    /// <summary>
    /// Manages an NPC's needs (hunger, energy, etc.)
    /// Needs drain over time and must be satisfied to prevent death.
    /// 
    /// NEEDS:
    /// - Hunger: Decreases over time. Eat to restore. Die at 0.
    /// - Energy: Decreases over time (faster when working). Sleep to restore. Die at 0.
    /// - Gold: Doesn't kill, but prevents buying food/services.
    /// 
    /// THRESHOLDS:
    /// - Critical (< 20): NPC will drop everything to address this need
    /// - Low (< 40): NPC will seek to address when convenient
    /// - Normal (40+): No action needed
    /// </summary>
    public class NPCNeeds : MonoBehaviour
    {
        // ============================================
        // NEED VALUES (Editable in Inspector)
        // ============================================

        [Header("Current Needs (0-100)")]
        [Range(0, 100)]
        [SerializeField] private float _hunger = 100f;
        
        [Range(0, 100)]
        [SerializeField] private float _energy = 100f;
        
        [SerializeField] private float _gold = 20f;

        [Header("Drain Rates (per tick)")]
        [Tooltip("How much hunger decreases per tick")]
        public float hungerDrainRate = 1.5f;
        
        [Tooltip("How much energy decreases per tick (base rate)")]
        public float energyDrainRate = 1f;
        
        [Tooltip("Energy drain multiplier when working")]
        public float workEnergyMultiplier = 2f;

        [Header("Recovery Rates (per tick)")]
        [Tooltip("Energy recovered per tick while sleeping")]
        public float sleepRecoveryRate = 8f;
        
        [Tooltip("Hunger recovered when eating")]
        public float eatRecoveryAmount = 60f;

        [Header("Thresholds")]
        [Tooltip("Below this value, need is CRITICAL")]
        public float criticalThreshold = 20f;
        
        [Tooltip("Below this value, need is LOW")]
        public float lowThreshold = 40f;

        [Header("Death Settings")]
        [Tooltip("Can this NPC die from unmet needs?")]
        public bool canDieFromNeeds = true;

        // ============================================
        // COMPONENT REFERENCES
        // ============================================

        private NPCIdentity identity;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public float Hunger => _hunger;
        public float Energy => _energy;
        public float Gold => _gold;

        public bool IsHungerCritical => _hunger < criticalThreshold;
        public bool IsEnergyCritical => _energy < criticalThreshold;
        public bool IsHungerLow => _hunger < lowThreshold;
        public bool IsEnergyLow => _energy < lowThreshold;

        /// <summary>
        /// Returns the most critical need, or null if all needs are fine.
        /// </summary>
        public NeedType? MostCriticalNeed
        {
            get
            {
                if (IsEnergyCritical) return NeedType.Energy;
                if (IsHungerCritical) return NeedType.Hunger;
                return null;
            }
        }

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void Awake()
        {
            identity = GetComponent<NPCIdentity>();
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

            // Drain needs
            DrainNeeds();

            // Check for critical needs
            CheckCriticalNeeds();

            // Check for death
            if (canDieFromNeeds)
                CheckDeath();

            // Recover if appropriate
            ProcessRecovery();
        }

        private void DrainNeeds()
        {
            // Hunger always drains
            _hunger -= hungerDrainRate;

            // Energy drains faster when working
            float energyDrain = energyDrainRate;
            if (identity.IsWorking)
                energyDrain *= workEnergyMultiplier;
            
            // Energy doesn't drain while sleeping
            if (!identity.IsSleeping)
                _energy -= energyDrain;

            // Clamp values
            _hunger = Mathf.Clamp(_hunger, 0, 100);
            _energy = Mathf.Clamp(_energy, 0, 100);
        }

        private void CheckCriticalNeeds()
        {
            // Fire events when needs become critical
            if (_energy < criticalThreshold && _energy + energyDrainRate >= criticalThreshold)
            {
                EventBus.Publish(new NPCNeedCriticalEvent
                {
                    npc = identity,
                    need = NeedType.Energy,
                    currentValue = _energy
                });
            }

            if (_hunger < criticalThreshold && _hunger + hungerDrainRate >= criticalThreshold)
            {
                EventBus.Publish(new NPCNeedCriticalEvent
                {
                    npc = identity,
                    need = NeedType.Hunger,
                    currentValue = _hunger
                });
            }
        }

        private void CheckDeath()
        {
            if (_hunger <= 0)
            {
                identity.Die(DeathCause.Starvation);
            }
            else if (_energy <= 0)
            {
                identity.Die(DeathCause.Exhaustion);
            }
        }

        private void ProcessRecovery()
        {
            // Recover energy while sleeping
            if (identity.IsSleeping)
            {
                _energy += sleepRecoveryRate;
                _energy = Mathf.Clamp(_energy, 0, 100);
            }
        }

        // ============================================
        // PUBLIC METHODS
        // ============================================

        /// <summary>
        /// NPC eats food. Call this when they acquire food.
        /// </summary>
        public void Eat(float amount = -1)
        {
            float recovery = amount > 0 ? amount : eatRecoveryAmount;
            _hunger += recovery;
            _hunger = Mathf.Clamp(_hunger, 0, 100);
            
            Debug.Log($"[{identity.npcName}] Ate food, hunger now {_hunger:F0}");
        }

        /// <summary>
        /// Add or remove gold.
        /// </summary>
        public void ModifyGold(float amount)
        {
            _gold += amount;
            _gold = Mathf.Max(0, _gold);
        }

        /// <summary>
        /// Check if NPC can afford something.
        /// </summary>
        public bool CanAfford(float cost)
        {
            return _gold >= cost;
        }

        /// <summary>
        /// Spend gold if possible.
        /// </summary>
        public bool TrySpend(float cost)
        {
            if (CanAfford(cost))
            {
                _gold -= cost;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Instantly restore all needs. Use for testing or special events.
        /// </summary>
        public void RestoreAll()
        {
            _hunger = 100f;
            _energy = 100f;
        }

        /// <summary>
        /// Set specific need values. Use for initialization.
        /// </summary>
        public void SetNeeds(float hunger, float energy, float gold)
        {
            _hunger = Mathf.Clamp(hunger, 0, 100);
            _energy = Mathf.Clamp(energy, 0, 100);
            _gold = Mathf.Max(0, gold);
        }
    }
}
