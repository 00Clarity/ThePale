using UnityEngine;
using UnityEditor;
using ThePale.Core;
using ThePale.Spawner;
using System.IO;

public class SetupVillageSystem : EditorWindow
{
    [MenuItem("The Pale/Setup Village System")]
    public static void Setup()
    {
        // Create directories
        string defsPath = "Assets/VillageData";
        string buildingDefsPath = defsPath + "/Buildings";
        string npcDefsPath = defsPath + "/NPCs";
        
        if (!AssetDatabase.IsValidFolder(defsPath))
            AssetDatabase.CreateFolder("Assets", "VillageData");
        if (!AssetDatabase.IsValidFolder(buildingDefsPath))
            AssetDatabase.CreateFolder(defsPath, "Buildings");
        if (!AssetDatabase.IsValidFolder(npcDefsPath))
            AssetDatabase.CreateFolder(defsPath, "NPCs");

        string modelsPath = "Assets/Models/town-prefabs";

        // ==========================================
        // BUILDING DEFINITIONS
        // ==========================================

        // Small Cottages (Homes)
        CreateBuildingDef(buildingDefsPath, "SmallCottageA", "Small Cottage A", LocationType.Home,
            $"{modelsPath}/small_cottage_a.fbx", 2, 6f, 5);
        CreateBuildingDef(buildingDefsPath, "SmallCottageB", "Small Cottage B", LocationType.Home,
            $"{modelsPath}/small_cottage_b.fbx", 2, 6f, 5);
        CreateBuildingDef(buildingDefsPath, "SmallCottageC", "Small Cottage C", LocationType.Home,
            $"{modelsPath}/small_cottage_c.fbx", 2, 6f, 5);

        // Medium Houses (Homes)
        CreateBuildingDef(buildingDefsPath, "MediumHouseA", "Medium House A", LocationType.Home,
            $"{modelsPath}/medium_house_a.fbx", 3, 8f, 4);
        CreateBuildingDef(buildingDefsPath, "MediumHouseB", "Medium House B", LocationType.Home,
            $"{modelsPath}/medium_house_b.fbx", 3, 8f, 4);
        CreateBuildingDef(buildingDefsPath, "MediumHouseC", "Medium House C", LocationType.Home,
            $"{modelsPath}/medium_house_c.fbx", 3, 8f, 4);

        // Large Houses (Homes)
        CreateBuildingDef(buildingDefsPath, "LargeHouseA", "Large House A", LocationType.Home,
            $"{modelsPath}/large_house_a.fbx", 4, 10f, 3);
        CreateBuildingDef(buildingDefsPath, "LargeHouseB", "Large House B", LocationType.Home,
            $"{modelsPath}/large_house_b.fbx", 4, 10f, 3);
        CreateBuildingDef(buildingDefsPath, "LargeHouseC", "Large House C", LocationType.Home,
            $"{modelsPath}/large_house_c.fbx", 4, 10f, 3);

        // Workplace buildings
        CreateBuildingDef(buildingDefsPath, "Blacksmith", "Blacksmith", LocationType.Workplace,
            $"{modelsPath}/blacksmith.fbx", 3, 10f, 7, 7, 18);
        CreateBuildingDef(buildingDefsPath, "FarmBuilding", "Farm", LocationType.Workplace,
            $"{modelsPath}/farm_building.fbx", 5, 12f, 6, 6, 18);
        CreateBuildingDef(buildingDefsPath, "MarketStall", "Market Stall", LocationType.Market,
            $"{modelsPath}/market_stall.fbx", 2, 6f, 6, 8, 17);

        // Special buildings
        CreateBuildingDef(buildingDefsPath, "Tavern", "Tavern", LocationType.Tavern,
            $"{modelsPath}/tavern.fbx", 10, 12f, 8, 10, 23);
        CreateBuildingDef(buildingDefsPath, "Barracks", "Barracks", LocationType.Barracks,
            $"{modelsPath}/barracks.fbx", 6, 12f, 7);
        CreateBuildingDef(buildingDefsPath, "GuardPost", "Guard Post", LocationType.Barracks,
            $"{modelsPath}/guard_post.fbx", 2, 8f, 6);

        // ==========================================
        // NPC DEFINITIONS
        // ==========================================

        CreateNPCDef(npcDefsPath, "Villager", "Villager", NPCArchetype.Villager,
            $"{modelsPath}/npc_villager.fbx", LocationType.Workplace, true, 8, 17,
            new[] { "Aldric", "Bran", "Cedric", "Dorian", "Fiona", "Greta", "Helena", "Iris" });

        CreateNPCDef(npcDefsPath, "Farmer", "Farmer", NPCArchetype.Farmer,
            $"{modelsPath}/npc_farmer.fbx", LocationType.Workplace, true, 6, 17,
            new[] { "Thorin", "Barley", "Wheat", "Silo", "Harvest", "Meadow", "Plow", "Seed" });

        CreateNPCDef(npcDefsPath, "Blacksmith_NPC", "Blacksmith", NPCArchetype.Blacksmith,
            $"{modelsPath}/npc_blacksmith.fbx", LocationType.Workplace, true, 7, 18,
            new[] { "Grimm", "Anvil", "Forge", "Vulcan", "Steel", "Iron" });

        CreateNPCDef(npcDefsPath, "Guard", "Guard", NPCArchetype.Guard,
            $"{modelsPath}/npc_guard.fbx", LocationType.Barracks, true, 6, 22,
            new[] { "Roland", "Gareth", "Tristan", "Lancelot", "Percival", "Galahad" });

        CreateNPCDef(npcDefsPath, "Merchant", "Merchant", NPCArchetype.Merchant,
            $"{modelsPath}/npc_merchant.fbx", LocationType.Market, true, 8, 17,
            new[] { "Marcus", "Felix", "Cassius", "Livia", "Portia", "Aurelia" }, 50f);

        CreateNPCDef(npcDefsPath, "Innkeeper", "Innkeeper", NPCArchetype.Innkeeper,
            $"{modelsPath}/npc_innkeeper.fbx", LocationType.Tavern, true, 10, 23,
            new[] { "Barley", "Mead", "Horace", "Rosie", "Butterbur", "Wort" }, 30f, false);

        // ==========================================
        // VILLAGE TEMPLATE
        // ==========================================

        CreateVillageTemplate(defsPath, buildingDefsPath, npcDefsPath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[SetupVillageSystem] All definitions created! Now run 'The Pale/Spawn Test Village' to place it in scene.");
    }

    [MenuItem("The Pale/Spawn Test Village")]
    public static void SpawnTestVillage()
    {
        // Load the template
        VillageTemplate template = AssetDatabase.LoadAssetAtPath<VillageTemplate>("Assets/VillageData/DunmerSettlement.asset");
        if (template == null)
        {
            Debug.LogError("Village template not found! Run 'The Pale/Setup Village System' first.");
            return;
        }

        // Find player spawn to place village nearby
        Vector3 spawnPos = Vector3.zero;
        
        // Try to find an existing player or spawn point
        var player = GameObject.FindObjectOfType<SimplePlayerController>();
        if (player != null)
        {
            spawnPos = player.transform.position;
            Debug.Log($"[SpawnTestVillage] Found player at {spawnPos}");
        }
        else
        {
            var spawnPoint = GameObject.FindObjectOfType<SpawnPoint>();
            if (spawnPoint != null)
            {
                spawnPos = spawnPoint.transform.position;
                Debug.Log($"[SpawnTestVillage] Found spawn point at {spawnPos}");
            }
        }

        // Place village 30 units away from player on X axis
        Vector3 villageCenter = spawnPos + new Vector3(30f, 0f, 0f);

        // Check for existing village spawner
        var existingSpawner = GameObject.FindObjectOfType<VillageSpawner>();
        if (existingSpawner != null)
        {
            Debug.Log("[SpawnTestVillage] Clearing existing village...");
            existingSpawner.ClearVillage();
            Undo.DestroyObjectImmediate(existingSpawner.gameObject);
        }

        // Create spawner object
        GameObject spawnerObj = new GameObject("VillageSpawner_TestVillage");
        Undo.RegisterCreatedObjectUndo(spawnerObj, "Create Village Spawner");
        spawnerObj.transform.position = villageCenter;

        // Add VillageSpawner
        VillageSpawner spawner = spawnerObj.AddComponent<VillageSpawner>();
        spawner.template = template;
        spawner.villageName = "Dunmer Settlement";
        spawner.snapToTerrain = true;
        spawner.verboseLogging = true;

        // Wire in DunmerVillager prefab + animator for NPC spawning
        // Try prefab first, fall back to scene object
        GameObject dunmerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/DunmerVillager.prefab");
        if (dunmerPrefab == null)
            dunmerPrefab = GameObject.Find("DunmerVillager");
        spawner.npcModelPrefab = dunmerPrefab;

        RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Characters/DunmerVillager/VillagerController.controller");
        spawner.npcAnimatorController = animCtrl;

        // Create VillageManager if needed
        if (VillageManager.Instance == null)
        {
            var existingManager = GameObject.FindObjectOfType<VillageManager>();
            if (existingManager == null)
            {
                GameObject managerObj = new GameObject("VillageManager");
                Undo.RegisterCreatedObjectUndo(managerObj, "Create Village Manager");
                managerObj.AddComponent<VillageManager>();
                Debug.Log("[SpawnTestVillage] Created VillageManager");
            }
        }

        // Spawn!
        spawner.SpawnVillage();

        // Select the spawner so user can see it
        Selection.activeGameObject = spawnerObj;

        Debug.Log($"[SpawnTestVillage] Village spawned at {villageCenter} with {spawner.SpawnedBuildings.Count} buildings and {spawner.SpawnedNPCs.Count} NPCs!");

        // Save the scene
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }

    // ==========================================
    // HELPER METHODS
    // ==========================================

    static void CreateBuildingDef(string folder, string fileName, string displayName,
        LocationType locType, string prefabPath, int maxOccupants, float minSpacing, int priority,
        int openHour = -1, int closeHour = -1)
    {
        string assetPath = $"{folder}/{fileName}.asset";
        
        // Skip if already exists
        if (AssetDatabase.LoadAssetAtPath<BuildingDefinition>(assetPath) != null)
        {
            Debug.Log($"[Setup] Building def already exists: {fileName}");
            return;
        }

        BuildingDefinition def = ScriptableObject.CreateInstance<BuildingDefinition>();
        def.buildingName = displayName;
        def.locationType = locType;
        def.maxOccupants = maxOccupants;
        def.minSpacing = minSpacing;
        def.priority = priority;
        def.openHour = openHour;
        def.closeHour = closeHour;
        def.terrainYOffset = 0.05f;

        // Load prefab
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            def.prefab = prefab;
            Debug.Log($"[Setup] Created building: {displayName} with prefab");
        }
        else
        {
            Debug.LogWarning($"[Setup] Created building: {displayName} - prefab not found at {prefabPath}");
        }

        AssetDatabase.CreateAsset(def, assetPath);
    }

    static void CreateNPCDef(string folder, string fileName, string displayName,
        NPCArchetype archetype, string prefabPath, LocationType workplaceType,
        bool hasJob, int workStart, int workEnd, string[] names, float startGold = 20f,
        bool visitsTavern = true)
    {
        string assetPath = $"{folder}/{fileName}.asset";

        if (AssetDatabase.LoadAssetAtPath<NPCDefinition>(assetPath) != null)
        {
            Debug.Log($"[Setup] NPC def already exists: {fileName}");
            return;
        }

        NPCDefinition def = ScriptableObject.CreateInstance<NPCDefinition>();
        def.baseName = displayName;
        def.archetype = archetype;
        def.workplaceType = workplaceType;
        def.hasJob = hasJob;
        def.workStartHour = workStart;
        def.workEndHour = workEnd;
        def.possibleNames = names;
        def.startingGold = startGold;
        def.visitsTavern = visitsTavern;
        def.tavernChance = visitsTavern ? 0.4f : 0f;

        // Load prefab
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            def.prefab = prefab;
            Debug.Log($"[Setup] Created NPC: {displayName} with prefab");
        }
        else
        {
            Debug.LogWarning($"[Setup] Created NPC: {displayName} - prefab not found at {prefabPath}");
        }

        AssetDatabase.CreateAsset(def, assetPath);
    }

    static void CreateVillageTemplate(string defsPath, string buildingDefsPath, string npcDefsPath)
    {
        string assetPath = $"{defsPath}/DunmerSettlement.asset";

        if (AssetDatabase.LoadAssetAtPath<VillageTemplate>(assetPath) != null)
        {
            Debug.Log("[Setup] Village template already exists");
            return;
        }

        VillageTemplate template = ScriptableObject.CreateInstance<VillageTemplate>();
        template.templateName = "Dunmer Settlement";
        template.villageBaseName = "Dunmer Settlement";
        template.villageRadius = 40f;
        template.minBuildingSpacing = 8f;
        template.layout = VillageLayout.Clustered;
        template.maxPlacementAttempts = 80;

        // Buildings - a nice mix
        template.buildings = new BuildingEntry[]
        {
            // Homes
            MakeBuildingEntry(buildingDefsPath, "SmallCottageA", 2),
            MakeBuildingEntry(buildingDefsPath, "SmallCottageB", 1),
            MakeBuildingEntry(buildingDefsPath, "MediumHouseA", 2),
            MakeBuildingEntry(buildingDefsPath, "MediumHouseB", 1),
            MakeBuildingEntry(buildingDefsPath, "LargeHouseA", 1),
            // Workplaces
            MakeBuildingEntry(buildingDefsPath, "Blacksmith", 1),
            MakeBuildingEntry(buildingDefsPath, "FarmBuilding", 1),
            MakeBuildingEntry(buildingDefsPath, "MarketStall", 1),
            // Special
            MakeBuildingEntry(buildingDefsPath, "Tavern", 1),
            MakeBuildingEntry(buildingDefsPath, "GuardPost", 1),
        };

        // NPCs
        template.npcs = new NPCEntry[]
        {
            MakeNPCEntry(npcDefsPath, "Villager", 4),
            MakeNPCEntry(npcDefsPath, "Farmer", 3),
            MakeNPCEntry(npcDefsPath, "Blacksmith_NPC", 1),
            MakeNPCEntry(npcDefsPath, "Guard", 2),
            MakeNPCEntry(npcDefsPath, "Merchant", 1),
            MakeNPCEntry(npcDefsPath, "Innkeeper", 1),
        };

        AssetDatabase.CreateAsset(template, assetPath);
        Debug.Log("[Setup] Created village template: Dunmer Settlement");
    }

    static BuildingEntry MakeBuildingEntry(string folder, string name, int count)
    {
        BuildingDefinition def = AssetDatabase.LoadAssetAtPath<BuildingDefinition>($"{folder}/{name}.asset");
        return new BuildingEntry { definition = def, count = count, required = true };
    }

    static NPCEntry MakeNPCEntry(string folder, string name, int count)
    {
        NPCDefinition def = AssetDatabase.LoadAssetAtPath<NPCDefinition>($"{folder}/{name}.asset");
        return new NPCEntry { definition = def, count = count };
    }
}
