using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using ThePale.Core;
using ThePale.Spawner;

/// <summary>
/// Fixes village spawned content:
/// 1. Adds MeshColliders to all buildings so player can't walk through
/// 2. Replaces spawned NPC capsules with proper DunmerVillager-style setup
///    (CapsuleCollider, NavMeshAgent, Animator+Controller, HealthSystem, HostileVillagerAI)
/// </summary>
public class FixVillageSetup : EditorWindow
{
    [MenuItem("The Pale/Fix Village (Colliders + NPCs)")]
    public static void Fix()
    {
        FixBuildingColliders();
        FixNPCs();
        
        // Save
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        
        Debug.Log("[FixVillage] Done! Buildings have colliders, NPCs have full AI setup.");
    }

    [MenuItem("The Pale/Fix Buildings Only (Add Colliders)")]
    public static void FixBuildingColliders()
    {
        int fixed_count = 0;
        
        // Find all Location components (buildings)
        var locations = Object.FindObjectsByType<Location>(FindObjectsSortMode.None);
        
        foreach (var location in locations)
        {
            GameObject building = location.gameObject;
            
            // Skip if it's an NPC-related object
            if (building.GetComponent<NPCIdentity>() != null) continue;
            
            // Add MeshColliders to all mesh children
            MeshFilter[] meshFilters = building.GetComponentsInChildren<MeshFilter>();
            foreach (var mf in meshFilters)
            {
                if (mf.sharedMesh == null) continue;
                
                // Skip if already has a collider
                Collider existing = mf.GetComponent<Collider>();
                if (existing != null) continue;
                
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false; // Non-convex for static buildings
                fixed_count++;
            }
            
            // Also check SkinnedMeshRenderers (unlikely for buildings but just in case)
            SkinnedMeshRenderer[] skinned = building.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var smr in skinned)
            {
                if (smr.sharedMesh == null) continue;
                Collider existing = smr.GetComponent<Collider>();
                if (existing != null) continue;
                
                MeshCollider mc = smr.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = smr.sharedMesh;
                mc.convex = false;
                fixed_count++;
            }
            
            // Make the building static for better performance
            building.isStatic = true;
            foreach (Transform child in building.GetComponentsInChildren<Transform>())
            {
                // Don't make occupant spots static (they're just empties)
                if (child.name.StartsWith("Spot_")) continue;
                child.gameObject.isStatic = true;
            }
        }
        
        Debug.Log($"[FixVillage] Added {fixed_count} MeshColliders to buildings");
    }

    [MenuItem("The Pale/Fix NPCs Only (Add AI)")]
    public static void FixNPCs()
    {
        // Find the DunmerVillager prefab to copy settings from
        string prefabPath = "Assets/Characters/DunmerVillager.prefab";
        GameObject dunmerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        
        // Load animator controller
        RuntimeAnimatorController animController = null;
        string controllerPath = "Assets/Characters/DunmerVillager/VillagerController.controller";
        animController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        
        if (animController == null)
        {
            Debug.LogWarning("[FixVillage] Could not find VillagerController. NPCs won't have animations.");
        }
        
        // Find the dunmer model to use as NPC visual
        // The DunmerVillager prefab uses dunmer_textured.fbx with DunmerSkin material
        GameObject dunmerModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ThePale/dunmer_textured.fbx");
        Material dunmerSkin = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DunmerSkin.mat");
        
        if (dunmerModel == null)
        {
            // Try alternate path
            dunmerModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Textures/Characters/dunmer_textured.fbx");
        }
        
        // Find all spawned NPCs (they have NPCIdentity from the village sim system)
        var npcs = Object.FindObjectsByType<NPCIdentity>(FindObjectsSortMode.None);
        int fixedCount = 0;
        
        foreach (var npc in npcs)
        {
            GameObject npcObj = npc.gameObject;
            
            // Skip if already has HostileVillagerAI (already fixed or standalone DunmerVillager)
            if (npcObj.GetComponent<HostileVillagerAI>() != null) continue;
            
            // Skip the standalone DunmerVillager in scene
            if (npcObj.name == "DunmerVillager") continue;
            
            Undo.RegisterCompleteObjectUndo(npcObj, "Fix NPC Setup");
            
            // --- VISUAL: Replace capsule placeholder with dunmer model ---
            
            // Remove existing primitive renderer (the capsule placeholder)
            MeshFilter existingMF = npcObj.GetComponent<MeshFilter>();
            MeshRenderer existingMR = npcObj.GetComponent<MeshRenderer>();
            if (existingMF != null) Object.DestroyImmediate(existingMF);
            if (existingMR != null) Object.DestroyImmediate(existingMR);
            
            // Remove capsule collider from primitive if it exists
            CapsuleCollider existingCapsule = npcObj.GetComponent<CapsuleCollider>();
            if (existingCapsule != null) Object.DestroyImmediate(existingCapsule);
            
            // If we have the dunmer model, instantiate it as child
            // The DunmerVillager prefab has the model as a child with specific transform
            if (dunmerPrefab != null)
            {
                // Check if NPC already has a skinned mesh child (from FBX prefab)
                SkinnedMeshRenderer existingSMR = npcObj.GetComponentInChildren<SkinnedMeshRenderer>();
                if (existingSMR != null)
                {
                    // Has a model already (from the npc_villager.fbx etc) - keep it
                    // Just make sure it has the DunmerSkin material
                    if (dunmerSkin != null)
                    {
                        existingSMR.sharedMaterial = dunmerSkin;
                    }
                }
            }
            
            // --- COLLIDER ---
            CapsuleCollider capsule = npcObj.GetComponent<CapsuleCollider>();
            if (capsule == null)
                capsule = npcObj.AddComponent<CapsuleCollider>();
            capsule.radius = 0.3f;
            capsule.height = 1.8f;
            capsule.center = new Vector3(0, 0.9f, 0);
            
            // --- NAV MESH AGENT ---
            // Remove the NPCMovement simple movement - we use NavMeshAgent
            NPCMovement movement = npcObj.GetComponent<NPCMovement>();
            if (movement != null)
            {
                // Keep it but it will detect NavMeshAgent and use it
            }
            
            NavMeshAgent agent = npcObj.GetComponent<NavMeshAgent>();
            if (agent == null)
                agent = npcObj.AddComponent<NavMeshAgent>();
            agent.speed = 1.5f;
            agent.angularSpeed = 120f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.5f;
            agent.baseOffset = 0f;
            
            // --- ANIMATOR ---
            Animator animator = npcObj.GetComponent<Animator>();
            if (animator == null)
                animator = npcObj.AddComponent<Animator>();
            
            if (animController != null)
            {
                animator.runtimeAnimatorController = animController;
            }
            animator.applyRootMotion = false;
            
            // --- HEALTH SYSTEM ---
            HealthSystem health = npcObj.GetComponent<HealthSystem>();
            if (health == null)
                health = npcObj.AddComponent<HealthSystem>();
            health.maxHealth = 100f;
            health.currentHealth = 100f;
            health.canRegenerate = false;
            
            // --- HOSTILE VILLAGER AI ---
            HostileVillagerAI ai = npcObj.GetComponent<HostileVillagerAI>();
            if (ai == null)
                ai = npcObj.AddComponent<HostileVillagerAI>();
            ai.wanderRadius = 15f; // Larger radius for village NPCs
            ai.minWaitTime = 3f;
            ai.maxWaitTime = 8f;
            ai.walkSpeed = 1.25f;
            ai.chaseSpeed = 3.5f;
            ai.attackRange = 2f;
            ai.attackCooldown = 1.5f;
            ai.attackDamage = 15f;
            ai.attackWindup = 0.4f;
            ai.animator = animator;
            
            // Disable the old VillagerWander if present
            VillagerWander oldWander = npcObj.GetComponent<VillagerWander>();
            if (oldWander != null)
                oldWander.enabled = false;
            
            // Disable the NPCSchedule/NPCNeeds tick-based system since HostileVillagerAI handles behavior
            // Keep them for data but disable tick subscription by disabling the components
            NPCSchedule schedule = npcObj.GetComponent<NPCSchedule>();
            if (schedule != null)
                schedule.enabled = false;
            
            // Keep NPCNeeds active for the village simulation data (hunger etc)
            // but the AI behavior is driven by HostileVillagerAI
            
            // Tag as "Enemy" if the tag exists, otherwise leave as Untagged
            // (Player needs "Player" tag for AI to find it)
            
            fixedCount++;
            Debug.Log($"[FixVillage] Fixed NPC: {npcObj.name} - added CapsuleCollider, NavMeshAgent, Animator, HealthSystem, HostileVillagerAI");
        }
        
        Debug.Log($"[FixVillage] Fixed {fixedCount} NPCs with full DunmerVillager-style AI");
    }
}
