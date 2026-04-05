using UnityEngine;
using ThePale.Core;

namespace ThePale.Spawner
{
    /// <summary>
    /// Defines a building type that can be spawned in a village.
    /// Create these in Project: Right-click → Create → The Pale → Building Definition
    /// 
    /// Each definition represents a TYPE of building (e.g., "Small House", "Farm", "Tavern")
    /// The spawner uses these to place buildings and configure their Location components.
    /// </summary>
    [CreateAssetMenu(fileName = "New Building", menuName = "The Pale/Building Definition")]
    public class BuildingDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Display name for this building type")]
        public string buildingName = "Building";

        [Tooltip("What type of location is this?")]
        public LocationType locationType = LocationType.Home;

        [Header("Prefab")]
        [Tooltip("The prefab to spawn. If null, spawns a placeholder cube.")]
        public GameObject prefab;

        [Header("Interactables (optional)")]
        [Tooltip("If true, spawner will instantiate interactablesPrefab as a child of the spawned building.")]
        public bool spawnInteractables = false;

        [Tooltip("Prefab containing interactable props for this building (beds, chests, forge, etc.).")]
        public GameObject interactablesPrefab;

        [Tooltip("Local position offset applied to interactablesPrefab after parenting to the building.")]
        public Vector3 interactablesLocalOffset = Vector3.zero;

        [Tooltip("If true, interactables inherit building rotation; if false, they keep world rotation.")]
        public bool interactablesInheritRotation = true;

        [Tooltip("Scale to apply to the prefab")]
        public Vector3 scale = Vector3.one;

        [Tooltip("Rotation offset (Euler angles)")]
        public Vector3 rotationOffset = Vector3.zero;

        [Header("Occupancy")]
        [Tooltip("How many NPCs can occupy this building at once")]
        [Range(1, 20)]
        public int maxOccupants = 1;

        [Tooltip("Relative positions for occupant spots (local space). If empty, generates defaults.")]
        public Vector3[] occupantSpotOffsets;

        [Header("Schedule (Optional)")]
        [Tooltip("Hour this building opens. -1 = always open")]
        [Range(-1, 23)]
        public int openHour = -1;

        [Tooltip("Hour this building closes. -1 = never closes")]
        [Range(-1, 23)]
        public int closeHour = -1;

        [Header("Spawning")]
        [Tooltip("Minimum distance from other buildings of any type")]
        public float minSpacing = 5f;

        [Tooltip("Horizontal footprint radius for spacing (XZ). 0 = estimate from prefab mesh bounds.")]
        public float placementFootprintRadius;

        [Tooltip("How important is this building? Higher = placed first, closer to center")]
        [Range(0, 10)]
        public int priority = 5;

        [Header("Colony — build costs (player orders)")]
        [Tooltip("Wood spent when ColonyPlayerOrders.TryOrderBuild succeeds.")]
        public int buildCostWood;
        [Tooltip("Stone spent on build.")]
        public int buildCostStone;
        [Tooltip("Food/rations spent on build (optional).")]
        public int buildCostFood;

        [Header("Terrain")]
        [Tooltip("Offset from terrain surface (Y axis)")]
        public float terrainYOffset = 0f;

        [Tooltip("Should this building align to terrain slope?")]
        public bool alignToTerrain = false;

        /// <summary>
        /// Get occupant spot offsets, generating defaults if none defined.
        /// </summary>
        public Vector3[] GetOccupantSpots()
        {
            if (occupantSpotOffsets != null && occupantSpotOffsets.Length > 0)
                return occupantSpotOffsets;

            // Generate default spots in a line in front of building
            Vector3[] defaults = new Vector3[maxOccupants];
            for (int i = 0; i < maxOccupants; i++)
            {
                float xOffset = (i - (maxOccupants - 1) / 2f) * 1.5f;
                defaults[i] = new Vector3(xOffset, 0, 2f);
            }
            return defaults;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Editor-only convenience: if props FBX exists and isn't linked yet, auto-link it.
            if (prefab == null || interactablesPrefab != null)
                return;

            string prefabPath = UnityEditor.AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(prefabPath))
                return;

            string baseName = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            string propsPath = $"Assets/Models/town-props/{baseName}_props.fbx";
            var props = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(propsPath);
            if (props == null)
                return;

            interactablesPrefab = props;
            spawnInteractables = true;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
