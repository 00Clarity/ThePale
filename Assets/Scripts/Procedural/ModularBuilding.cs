using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Data container for a generated building.
/// Attach to generated building roots for later reference.
/// </summary>
public class ModularBuilding : MonoBehaviour
{
    public int floors = 1;
    public int widthUnits = 1;
    public int depthUnits = 1;
    public int seed;
    public BuildingType buildingType;
    
    public enum BuildingType
    {
        House,
        Shop,
        Tavern,
        Church,
        Barn,
        Tower
    }
}

/// <summary>
/// Static utility class for assembling modular buildings.
/// Uses consistent unit sizes matching the Medieval Kit.
/// </summary>
public static class BuildingAssembler
{
    // Medieval Kit uses 4-unit wall segments
    public const float WALL_UNIT = 4f;
    public const float FLOOR_HEIGHT = 3f;
    
    public struct BuildingConfig
    {
        public int widthUnits;      // Width in wall units
        public int depthUnits;      // Depth in wall units
        public int floors;
        public bool hasBalcony;
        public bool hasChimney;
        public ModularBuilding.BuildingType type;
    }
    
    public static GameObject AssembleBuilding(
        BuildingConfig config,
        TownGenerator.PrefabSet prefabs,
        System.Random rng,
        Transform parent = null)
    {
        GameObject building = new GameObject($"Building_{config.type}_{config.widthUnits}x{config.depthUnits}");
        if (parent != null)
            building.transform.SetParent(parent);
        
        // Add identifier component
        var buildingData = building.AddComponent<ModularBuilding>();
        buildingData.floors = config.floors;
        buildingData.widthUnits = config.widthUnits;
        buildingData.depthUnits = config.depthUnits;
        buildingData.buildingType = config.type;
        
        float width = config.widthUnits * WALL_UNIT;
        float depth = config.depthUnits * WALL_UNIT;
        
        // Create floor groups
        for (int floor = 0; floor < config.floors; floor++)
        {
            GameObject floorGroup = new GameObject($"Floor_{floor}");
            floorGroup.transform.SetParent(building.transform);
            floorGroup.transform.localPosition = new Vector3(0, floor * FLOOR_HEIGHT, 0);
            
            AssembleFloor(
                floorGroup.transform,
                config.widthUnits,
                config.depthUnits,
                floor == 0,
                floor == config.floors - 1 && config.hasBalcony,
                prefabs,
                rng
            );
        }
        
        // Roof
        GameObject roofGroup = new GameObject("Roof");
        roofGroup.transform.SetParent(building.transform);
        roofGroup.transform.localPosition = new Vector3(0, config.floors * FLOOR_HEIGHT, 0);
        AssembleRoof(roofGroup.transform, config.widthUnits, config.depthUnits, prefabs, rng);
        
        // Chimney
        if (config.hasChimney && prefabs.chimneyPrefabs != null && prefabs.chimneyPrefabs.Length > 0)
        {
            var chimney = Object.Instantiate(
                prefabs.chimneyPrefabs[rng.Next(prefabs.chimneyPrefabs.Length)],
                roofGroup.transform
            );
            chimney.transform.localPosition = new Vector3(
                width * 0.25f * (rng.Next(2) == 0 ? 1 : -1),
                1f,
                0
            );
        }
        
        return building;
    }
    
    static void AssembleFloor(
        Transform parent,
        int widthUnits,
        int depthUnits,
        bool isGround,
        bool hasBalcony,
        TownGenerator.PrefabSet prefabs,
        System.Random rng)
    {
        float width = widthUnits * WALL_UNIT;
        float depth = depthUnits * WALL_UNIT;
        float halfW = width / 2f;
        float halfD = depth / 2f;
        
        // Front wall (Z-)
        for (int i = 0; i < widthUnits; i++)
        {
            float x = -halfW + WALL_UNIT / 2f + i * WALL_UNIT;
            Vector3 pos = new Vector3(x, 0, -halfD);
            
            GameObject wall;
            if (isGround && i == widthUnits / 2)
            {
                // Door in center of ground floor front
                wall = GetRandom(prefabs.wallDoorPrefabs, rng);
            }
            else if (!isGround && rng.NextDouble() < 0.6)
            {
                wall = GetRandom(prefabs.wallWindowPrefabs, rng);
            }
            else
            {
                wall = GetRandom(prefabs.wallPrefabs, rng);
            }
            
            if (wall != null)
                Place(wall, parent, pos, Quaternion.identity);
        }
        
        // Back wall (Z+)
        for (int i = 0; i < widthUnits; i++)
        {
            float x = -halfW + WALL_UNIT / 2f + i * WALL_UNIT;
            Vector3 pos = new Vector3(x, 0, halfD);
            
            GameObject wall = !isGround && rng.NextDouble() < 0.4
                ? GetRandom(prefabs.wallWindowPrefabs, rng)
                : GetRandom(prefabs.wallPrefabs, rng);
            
            if (wall != null)
                Place(wall, parent, pos, Quaternion.Euler(0, 180, 0));
        }
        
        // Left wall (X-)
        for (int i = 0; i < depthUnits; i++)
        {
            float z = -halfD + WALL_UNIT / 2f + i * WALL_UNIT;
            Vector3 pos = new Vector3(-halfW, 0, z);
            
            GameObject wall = !isGround && rng.NextDouble() < 0.3
                ? GetRandom(prefabs.wallWindowPrefabs, rng)
                : GetRandom(prefabs.wallPrefabs, rng);
            
            if (wall != null)
                Place(wall, parent, pos, Quaternion.Euler(0, -90, 0));
        }
        
        // Right wall (X+)
        for (int i = 0; i < depthUnits; i++)
        {
            float z = -halfD + WALL_UNIT / 2f + i * WALL_UNIT;
            Vector3 pos = new Vector3(halfW, 0, z);
            
            GameObject wall = !isGround && rng.NextDouble() < 0.3
                ? GetRandom(prefabs.wallWindowPrefabs, rng)
                : GetRandom(prefabs.wallPrefabs, rng);
            
            if (wall != null)
                Place(wall, parent, pos, Quaternion.Euler(0, 90, 0));
        }
        
        // Corners
        if (prefabs.cornerPrefabs != null && prefabs.cornerPrefabs.Length > 0)
        {
            var corner = prefabs.cornerPrefabs[rng.Next(prefabs.cornerPrefabs.Length)];
            Place(corner, parent, new Vector3(-halfW, 0, -halfD), Quaternion.Euler(0, 0, 0));
            Place(corner, parent, new Vector3(halfW, 0, -halfD), Quaternion.Euler(0, 90, 0));
            Place(corner, parent, new Vector3(halfW, 0, halfD), Quaternion.Euler(0, 180, 0));
            Place(corner, parent, new Vector3(-halfW, 0, halfD), Quaternion.Euler(0, 270, 0));
        }
        
        // Floor surface
        var floor = GetRandom(prefabs.floorPrefabs, rng);
        if (floor != null)
        {
            // Scale floor to fit or tile it
            Place(floor, parent, Vector3.zero, Quaternion.identity);
        }
    }
    
    static void AssembleRoof(
        Transform parent,
        int widthUnits,
        int depthUnits,
        TownGenerator.PrefabSet prefabs,
        System.Random rng)
    {
        if (prefabs.roofPrefabs == null || prefabs.roofPrefabs.Length == 0) return;
        
        // Find best matching roof size
        // Kit has roofs like: Roof_RoundTiles_4x4, 4x6, 4x8, 6x6, 6x8, etc.
        var roof = GetRandom(prefabs.roofPrefabs, rng);
        if (roof != null)
        {
            Place(roof, parent, Vector3.zero, Quaternion.identity);
        }
        
        // Roof front gables
        if (prefabs.roofFrontPrefabs != null && prefabs.roofFrontPrefabs.Length > 0)
        {
            float halfD = depthUnits * WALL_UNIT / 2f;
            var front = GetRandom(prefabs.roofFrontPrefabs, rng);
            if (front != null && rng.NextDouble() < 0.8)
            {
                Place(front, parent, new Vector3(0, 0, -halfD), Quaternion.identity);
                Place(front, parent, new Vector3(0, 0, halfD), Quaternion.Euler(0, 180, 0));
            }
        }
    }
    
    static GameObject GetRandom(GameObject[] array, System.Random rng)
    {
        if (array == null || array.Length == 0) return null;
        return array[rng.Next(array.Length)];
    }
    
    static void Place(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot)
    {
        if (prefab == null) return;
        var obj = Object.Instantiate(prefab, parent);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = localRot;
    }
}
