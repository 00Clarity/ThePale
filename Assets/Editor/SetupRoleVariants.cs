using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using System.IO;
using ThePale.Core;
using ThePale.Spawner;

/// <summary>
/// Editor tool to create role-variant prefabs from the exported DunmerVillager FBX variants.
/// 
/// Run via: Tools → The Pale → Setup Role Variant Prefabs
/// 
/// Creates prefabs with:
/// - Animator (VillagerController)
/// - NavMeshAgent
/// - CapsuleCollider
/// - HostileVillagerAI
/// - HealthSystem
/// 
/// Also creates/updates NPCDefinition assets pointing to the correct prefab.
/// </summary>
public class SetupRoleVariants : Editor
{
    private static readonly string VARIANTS_DIR = "Assets/Characters/RoleVariants";
    private static readonly string PREFABS_DIR = "Assets/Characters/RoleVariants/Prefabs";
    private static readonly string NPC_DEFS_DIR = "Assets/VillageData/NPCTypes";
    private static readonly string CONTROLLER_PATH = "Assets/Characters/DunmerVillager/VillagerController.controller";
    private static readonly string SKIN_MAT_PATH = "Assets/Materials/DunmerSkin.mat";

    struct RoleDef
    {
        public string fileName;
        public string displayName;
        public NPCArchetype archetype;
        public LocationType workplaceType;
        public bool hasJob;
        public bool noWorkplaceNeeded;
    }

    private static readonly RoleDef[] ROLES = new RoleDef[]
    {
        new RoleDef { fileName = "DunmerVillager_villager",   displayName = "Villager",   archetype = NPCArchetype.Villager,   workplaceType = LocationType.Workplace, hasJob = false, noWorkplaceNeeded = true },
        new RoleDef { fileName = "DunmerVillager_farmer",     displayName = "Farmer",     archetype = NPCArchetype.Farmer,     workplaceType = LocationType.Workplace, hasJob = true,  noWorkplaceNeeded = false },
        new RoleDef { fileName = "DunmerVillager_blacksmith", displayName = "Blacksmith", archetype = NPCArchetype.Blacksmith, workplaceType = LocationType.Workplace, hasJob = true,  noWorkplaceNeeded = false },
        new RoleDef { fileName = "DunmerVillager_guard",      displayName = "Guard",      archetype = NPCArchetype.Guard,      workplaceType = LocationType.Workplace, hasJob = true,  noWorkplaceNeeded = true },
        new RoleDef { fileName = "DunmerVillager_innkeeper",  displayName = "Innkeeper",  archetype = NPCArchetype.Innkeeper,  workplaceType = LocationType.Tavern,    hasJob = true,  noWorkplaceNeeded = false },
        new RoleDef { fileName = "DunmerVillager_merchant",   displayName = "Merchant",   archetype = NPCArchetype.Merchant,   workplaceType = LocationType.Market,    hasJob = true,  noWorkplaceNeeded = false },
    };

    [MenuItem("Tools/The Pale/Setup Role Variant Prefabs")]
    public static void SetupVariants()
    {
        // Ensure directories exist
        if (!AssetDatabase.IsValidFolder(PREFABS_DIR))
        {
            AssetDatabase.CreateFolder("Assets/Characters/RoleVariants", "Prefabs");
        }
        if (!AssetDatabase.IsValidFolder("Assets/VillageData"))
        {
            AssetDatabase.CreateFolder("Assets", "VillageData");
        }
        if (!AssetDatabase.IsValidFolder(NPC_DEFS_DIR))
        {
            AssetDatabase.CreateFolder("Assets/VillageData", "NPCTypes");
        }

        // Load shared assets
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CONTROLLER_PATH);
        if (controller == null)
        {
            Debug.LogError($"[SetupRoleVariants] VillagerController not found at {CONTROLLER_PATH}");
            return;
        }

        var skinMat = AssetDatabase.LoadAssetAtPath<Material>(SKIN_MAT_PATH);

        int created = 0;

        foreach (var role in ROLES)
        {
            string fbxPath = $"{VARIANTS_DIR}/{role.fileName}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null)
            {
                Debug.LogWarning($"[SetupRoleVariants] FBX not found: {fbxPath}");
                continue;
            }

            // Configure import settings
            ConfigureImportSettings(fbxPath);

            // Create prefab
            string prefabPath = $"{PREFABS_DIR}/{role.displayName}.prefab";
            CreatePrefab(model, prefabPath, role, controller, skinMat);

            // Create/update NPC Definition
            CreateNPCDefinition(role, prefabPath);

            created++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[SetupRoleVariants] Created {created} role variant prefabs in {PREFABS_DIR}");
        Debug.Log($"[SetupRoleVariants] Created {created} NPC definitions in {NPC_DEFS_DIR}");
    }

    private static void ConfigureImportSettings(string fbxPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;

        // Match the DunmerVillager T-Pose import settings
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = false;  // Animations come from separate clips
        importer.importCameras = false;
        importer.importLights = false;
        importer.isReadable = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None; // We assign our own

        importer.SaveAndReimport();
    }

    private static void CreatePrefab(GameObject model, string prefabPath, RoleDef role, 
                                      RuntimeAnimatorController controller, Material skinMat)
    {
        // Instantiate the model
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = role.displayName;

        // Apply skin material to all renderers
        if (skinMat != null)
        {
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = skinMat;
                }
                renderer.sharedMaterials = mats;
            }
        }

        // Disable cameras/lights that came from FBX
        foreach (var cam in instance.GetComponentsInChildren<Camera>())
            DestroyImmediate(cam.gameObject);
        foreach (var light in instance.GetComponentsInChildren<Light>())
            DestroyImmediate(light.gameObject);

        // Add/configure Animator
        Animator animator = instance.GetComponent<Animator>();
        if (animator == null)
            animator = instance.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Add CapsuleCollider
        CapsuleCollider capsule = instance.GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = instance.AddComponent<CapsuleCollider>();
        capsule.radius = 0.3f;
        capsule.height = 1.8f;
        capsule.center = new Vector3(0, 0.9f, 0);

        // Add NavMeshAgent
        NavMeshAgent agent = instance.GetComponent<NavMeshAgent>();
        if (agent == null)
            agent = instance.AddComponent<NavMeshAgent>();
        agent.speed = 1.5f;
        agent.angularSpeed = 120f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.5f;

        // Add HealthSystem
        HealthSystem health = instance.GetComponent<HealthSystem>();
        if (health == null)
            health = instance.AddComponent<HealthSystem>();
        health.maxHealth = 100f;
        health.currentHealth = 100f;

        // Add HostileVillagerAI
        HostileVillagerAI ai = instance.GetComponent<HostileVillagerAI>();
        if (ai == null)
            ai = instance.AddComponent<HostileVillagerAI>();
        ai.animator = animator;
        ai.wanderRadius = 10f;
        ai.walkSpeed = 1.5f;

        // Save as prefab
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        DestroyImmediate(instance);

        Debug.Log($"  Created prefab: {prefabPath}");
    }

    private static void CreateNPCDefinition(RoleDef role, string prefabPath)
    {
        string defPath = $"{NPC_DEFS_DIR}/{role.displayName}NPC.asset";

        NPCDefinition def = AssetDatabase.LoadAssetAtPath<NPCDefinition>(defPath);
        if (def == null)
        {
            def = ScriptableObject.CreateInstance<NPCDefinition>();
            AssetDatabase.CreateAsset(def, defPath);
        }

        def.baseName = role.displayName;
        def.archetype = role.archetype;
        def.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        def.hasJob = role.hasJob;
        def.workplaceType = role.workplaceType;
        def.noWorkplaceNeeded = role.noWorkplaceNeeded;

        EditorUtility.SetDirty(def);
        Debug.Log($"  Created NPC definition: {defPath}");
    }
}
