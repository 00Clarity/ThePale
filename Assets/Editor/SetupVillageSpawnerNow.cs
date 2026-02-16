using UnityEngine;
using UnityEditor;
using ThePale.Core;
using ThePale.Spawner;

/// <summary>
/// One-click setup: creates VillageSpawner in the scene with the DunmerVillager prefab
/// assigned as the NPC model. Also ensures TimeSystem exists.
/// 
/// Run via: Tools → The Pale → Setup Village Spawner Now
/// </summary>
public class SetupVillageSpawnerNow : Editor
{
    [MenuItem("Tools/The Pale/Setup Village Spawner Now")]
    public static void Setup()
    {
        // Find the DunmerVillager prefab
        string prefabPath = "Assets/Characters/DunmerVillager.prefab";
        GameObject dunmerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (dunmerPrefab == null)
        {
            Debug.LogError($"[Setup] DunmerVillager prefab not found at {prefabPath}!");
            return;
        }

        // Find the VillagerController
        string controllerPath = "Assets/Characters/DunmerVillager/VillagerController.controller";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);

        // --- VILLAGE SPAWNER ---
        // Find existing or create new
        VillageSpawner spawner = Object.FindObjectOfType<VillageSpawner>();
        if (spawner == null)
        {
            // Find VillageManager to place spawner nearby
            VillageManager manager = Object.FindObjectOfType<VillageManager>();
            Vector3 spawnPos = Vector3.zero;
            if (manager != null)
                spawnPos = manager.transform.position;

            GameObject spawnerObj = new GameObject("VillageSpawner");
            spawnerObj.transform.position = spawnPos;
            spawner = spawnerObj.AddComponent<VillageSpawner>();
            Debug.Log("[Setup] Created VillageSpawner");
        }
        else
        {
            Debug.Log("[Setup] Found existing VillageSpawner");
        }

        // Set the NPC model prefab to DunmerVillager
        spawner.npcModelPrefab = dunmerPrefab;
        spawner.npcAnimatorController = controller;
        spawner.verboseLogging = true;

        EditorUtility.SetDirty(spawner);
        Debug.Log($"[Setup] VillageSpawner.npcModelPrefab = {dunmerPrefab.name}");
        Debug.Log($"[Setup] VillageSpawner.npcAnimatorController = {(controller != null ? controller.name : "null")}");

        // --- Also fix any EXISTING spawned NPCs in the scene ---
        // Find all HostileVillagerAI in scene and make sure they have animators
        var allAI = Object.FindObjectsOfType<HostileVillagerAI>();
        int fixedCount = 0;
        foreach (var ai in allAI)
        {
            if (ai.animator == null)
            {
                ai.animator = ai.GetComponentInChildren<Animator>();
                if (ai.animator != null)
                {
                    EditorUtility.SetDirty(ai);
                    fixedCount++;
                }
            }
            // Make sure animator has the controller
            if (ai.animator != null && ai.animator.runtimeAnimatorController == null && controller != null)
            {
                ai.animator.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(ai.animator);
                fixedCount++;
            }
        }
        if (fixedCount > 0)
            Debug.Log($"[Setup] Fixed {fixedCount} NPC animator references");

        // --- TIME SYSTEM ---
        TimeSystem timeSys = Object.FindObjectOfType<TimeSystem>();
        if (timeSys == null)
        {
            GameObject timeObj = new GameObject("TimeSystem");
            timeObj.AddComponent<TimeSystem>();
            Debug.Log("[Setup] Created TimeSystem");
        }
        else
        {
            Debug.Log("[Setup] TimeSystem already exists");
        }

        Debug.Log("[Setup] Done! Assign a VillageTemplate to the spawner, then click 'Spawn Village'.");
    }
}
