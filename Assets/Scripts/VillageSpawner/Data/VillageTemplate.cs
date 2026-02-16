using System;
using UnityEngine;

namespace ThePale.Spawner
{
    /// <summary>
    /// Defines the composition of a village - what buildings and NPCs to spawn.
    /// Create these in Project: Right-click → Create → The Pale → Village Template
    /// 
    /// A template is like a recipe: "This village has 5 houses, 1 tavern, 1 farm,
    /// and spawns 8 farmers + 1 innkeeper."
    /// </summary>
    [CreateAssetMenu(fileName = "New Village", menuName = "The Pale/Village Template")]
    public class VillageTemplate : ScriptableObject
    {
        [Header("Village Identity")]
        [Tooltip("Name of this village type (e.g., 'Small Farming Village')")]
        public string templateName = "Village";

        [Tooltip("Base name for spawned villages. Numbers appended if multiple.")]
        public string villageBaseName = "Settlement";

        [Header("Layout")]
        [Tooltip("Radius of the village area")]
        public float villageRadius = 50f;

        [Tooltip("Minimum distance between any two buildings")]
        public float minBuildingSpacing = 8f;

        [Tooltip("How buildings are arranged")]
        public VillageLayout layout = VillageLayout.Clustered;

        [Header("Buildings")]
        [Tooltip("What buildings to spawn and how many")]
        public BuildingEntry[] buildings;

        [Header("NPCs")]
        [Tooltip("What NPCs to spawn and how many")]
        public NPCEntry[] npcs;

        [Header("Generation Settings")]
        [Tooltip("Random seed. 0 = random each time.")]
        public int seed = 0;

        [Tooltip("Maximum attempts to place a building before giving up")]
        public int maxPlacementAttempts = 50;

        /// <summary>
        /// Get total building count.
        /// </summary>
        public int TotalBuildings
        {
            get
            {
                int total = 0;
                if (buildings != null)
                {
                    foreach (var b in buildings)
                        total += b.count;
                }
                return total;
            }
        }

        /// <summary>
        /// Get total NPC count.
        /// </summary>
        public int TotalNPCs
        {
            get
            {
                int total = 0;
                if (npcs != null)
                {
                    foreach (var n in npcs)
                        total += n.count;
                }
                return total;
            }
        }
    }

    /// <summary>
    /// Entry defining how many of a building type to spawn.
    /// </summary>
    [Serializable]
    public class BuildingEntry
    {
        [Tooltip("The building definition to use")]
        public BuildingDefinition definition;

        [Tooltip("How many of this building to spawn")]
        [Range(1, 50)]
        public int count = 1;

        [Tooltip("If true, these buildings must be placed (failure = error)")]
        public bool required = true;
    }

    /// <summary>
    /// Entry defining how many of an NPC type to spawn.
    /// </summary>
    [Serializable]
    public class NPCEntry
    {
        [Tooltip("The NPC definition to use")]
        public NPCDefinition definition;

        [Tooltip("How many of this NPC to spawn")]
        [Range(1, 100)]
        public int count = 1;
    }

    /// <summary>
    /// How buildings are arranged in the village.
    /// </summary>
    public enum VillageLayout
    {
        /// <summary>Buildings clustered toward center, important buildings in middle.</summary>
        Clustered,
        
        /// <summary>Buildings in a rough grid pattern.</summary>
        Grid,
        
        /// <summary>Buildings along a main road.</summary>
        Linear,
        
        /// <summary>Buildings in a ring around a central area.</summary>
        Ring,
        
        /// <summary>Completely random placement within radius.</summary>
        Random
    }
}
