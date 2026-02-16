using UnityEngine;
using ThePale.Core;

namespace ThePale.Spawner
{
    /// <summary>
    /// Defines an NPC type that can be spawned in a village.
    /// Create these in Project: Right-click → Create → The Pale → NPC Definition
    /// 
    /// Each definition represents a TYPE of NPC (e.g., "Farmer", "Blacksmith", "Guard")
    /// The spawner uses these to create NPCs and configure their components.
    /// </summary>
    [CreateAssetMenu(fileName = "New NPC Type", menuName = "The Pale/NPC Definition")]
    public class NPCDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Base name for this NPC type. Numbers will be appended.")]
        public string baseName = "Villager";

        [Tooltip("What role does this NPC have?")]
        public NPCArchetype archetype = NPCArchetype.Villager;

        [Header("Prefab")]
        [Tooltip("The prefab to spawn. If null, spawns a placeholder capsule.")]
        public GameObject prefab;

        [Tooltip("Scale to apply to the prefab")]
        public Vector3 scale = Vector3.one;

        [Header("Starting Stats")]
        [Tooltip("Starting hunger (0-100)")]
        [Range(0, 100)]
        public float startingHunger = 100f;

        [Tooltip("Starting energy (0-100)")]
        [Range(0, 100)]
        public float startingEnergy = 100f;

        [Tooltip("Starting gold")]
        public float startingGold = 20f;

        [Header("Age")]
        [Tooltip("Minimum age when spawned")]
        [Range(18, 60)]
        public int minAge = 20;

        [Tooltip("Maximum age when spawned")]
        [Range(18, 80)]
        public int maxAge = 50;

        [Header("Schedule")]
        [Tooltip("Does this NPC type have a job?")]
        public bool hasJob = true;

        [Tooltip("Hour work starts")]
        [Range(0, 23)]
        public int workStartHour = 8;

        [Tooltip("Hour work ends")]
        [Range(0, 23)]
        public int workEndHour = 17;

        [Tooltip("Does this NPC visit the tavern?")]
        public bool visitsTavern = true;

        [Tooltip("Chance to visit tavern in evening (0-1)")]
        [Range(0, 1)]
        public float tavernChance = 0.3f;

        [Header("Workplace Requirements")]
        [Tooltip("What type of workplace does this NPC need?")]
        public LocationType workplaceType = LocationType.Workplace;

        [Tooltip("If true, this NPC doesn't need a workplace (e.g., beggar, guard)")]
        public bool noWorkplaceNeeded = false;

        [Header("Name Generation")]
        [Tooltip("Possible first names. If empty, uses defaults.")]
        public string[] possibleNames;

        /// <summary>
        /// Generate a random name for this NPC type.
        /// </summary>
        public string GenerateName(int index)
        {
            if (possibleNames != null && possibleNames.Length > 0)
            {
                return possibleNames[Random.Range(0, possibleNames.Length)];
            }

            // Default names
            string[] defaults = archetype switch
            {
                NPCArchetype.Farmer => new[] { "Aldric", "Bran", "Cedric", "Dorian", "Edwin", "Greta", "Helena", "Martha" },
                NPCArchetype.Merchant => new[] { "Marcus", "Felix", "Cassius", "Livia", "Portia", "Aurelia" },
                NPCArchetype.Blacksmith => new[] { "Grimm", "Thorin", "Vulcan", "Hephaestus", "Forge", "Anvil" },
                NPCArchetype.Guard => new[] { "Roland", "Gareth", "Tristan", "Lancelot", "Percival", "Galahad" },
                NPCArchetype.Innkeeper => new[] { "Barley", "Mead", "Horace", "Rosie", "Butterbur", "Wort" },
                NPCArchetype.Scholar => new[] { "Erasmus", "Ptolemy", "Archimedes", "Hypatia", "Thales", "Euclid" },
                NPCArchetype.Beggar => new[] { "Scrap", "Dusty", "Patches", "Bones", "Whisper", "Shadow" },
                _ => new[] { "Villager", "Peasant", "Commoner", "Settler", "Denizen" }
            };

            return defaults[Random.Range(0, defaults.Length)];
        }

        /// <summary>
        /// Generate a random age for this NPC.
        /// </summary>
        public int GenerateAge()
        {
            return Random.Range(minAge, maxAge + 1);
        }
    }
}
