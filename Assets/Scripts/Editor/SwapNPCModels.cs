using UnityEngine;
using UnityEditor;
using ThePale.Core;

/// <summary>
/// Replaces spawned NPC static meshes with the DunmerVillager prefab model
/// so animations work properly (needs SkinnedMeshRenderer + mixamorig skeleton).
/// </summary>
public class SwapNPCModels
{
    [MenuItem("The Pale/Swap NPC Models to Dunmer")]
    public static void SwapModels()
    {
        // Load the DunmerVillager prefab
        GameObject dunmerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/DunmerVillager.prefab");
        if (dunmerPrefab == null)
        {
            // Try finding it in scene as a template
            dunmerPrefab = GameObject.Find("DunmerVillager");
            if (dunmerPrefab == null)
            {
                Debug.LogError("[SwapNPC] Can't find DunmerVillager prefab or scene object!");
                return;
            }
        }

        // Load animator controller 
        RuntimeAnimatorController animController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Characters/DunmerVillager/VillagerController.controller");

        // Find all spawned NPCs
        var npcs = Object.FindObjectsByType<NPCIdentity>(FindObjectsSortMode.None);
        int swapped = 0;

        foreach (var npc in npcs)
        {
            GameObject npcObj = npc.gameObject;
            
            // Skip the standalone DunmerVillager template
            if (npcObj.name == "DunmerVillager") continue;
            
            // Skip NPCs that already have a SkinnedMeshRenderer (already using dunmer model)
            if (npcObj.GetComponentInChildren<SkinnedMeshRenderer>() != null) continue;
            
            // Skip if no static mesh children (nothing to replace)
            MeshRenderer[] staticMeshes = npcObj.GetComponentsInChildren<MeshRenderer>();
            if (staticMeshes.Length == 0) continue;

            Undo.RegisterCompleteObjectUndo(npcObj, "Swap NPC Model");

            // Store the NPC's current transform
            Vector3 pos = npcObj.transform.position;
            Quaternion rot = npcObj.transform.rotation;
            Vector3 scale = npcObj.transform.localScale;
            Transform parent = npcObj.transform.parent;

            // Delete all current mesh children (the static model parts like Dunmer, Eyes, Hat, etc)
            for (int i = npcObj.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = npcObj.transform.GetChild(i);
                // Keep Location spots (Spot_X) if any
                if (child.name.StartsWith("Spot_")) continue;
                Object.DestroyImmediate(child.gameObject);
            }

            // Now instantiate the dunmer prefab's children onto this NPC
            // We need: Dunmer (body), Eye_L, Eye_R, Mouth, Nose, mixamorig:Hips (skeleton)
            // Skip cameras and lights from the prefab
            foreach (Transform prefabChild in dunmerPrefab.transform)
            {
                string childName = prefabChild.name;
                
                // Skip cameras, lights, and other non-model stuff
                if (prefabChild.GetComponent<Camera>() != null) continue;
                if (prefabChild.GetComponent<Light>() != null) continue;
                
                // Instantiate this child under our NPC
                GameObject newChild = Object.Instantiate(prefabChild.gameObject, npcObj.transform);
                newChild.name = childName; // Remove "(Clone)" suffix
                
                // Copy local transform from prefab
                newChild.transform.localPosition = prefabChild.localPosition;
                newChild.transform.localRotation = prefabChild.localRotation;
                newChild.transform.localScale = prefabChild.localScale;
            }

            // Reset the NPC transform (the prefab might have changed it)
            npcObj.transform.position = pos;
            npcObj.transform.rotation = rot;
            // The DunmerVillager root is at scale 1, children are at scale 100
            // Our spawned NPCs are also at scale 1, so this should work
            npcObj.transform.localScale = Vector3.one;

            // Re-link the animator to the controller
            Animator animator = npcObj.GetComponent<Animator>();
            if (animator != null && animController != null)
            {
                animator.runtimeAnimatorController = animController;
                // The animator needs to be re-initialized to find the new skeleton
                animator.Rebind();
            }

            // Re-link HostileVillagerAI's animator reference
            HostileVillagerAI ai = npcObj.GetComponent<HostileVillagerAI>();
            if (ai != null && animator != null)
            {
                ai.animator = animator;
            }

            swapped++;
            Debug.Log($"[SwapNPC] Swapped {npcObj.name} to DunmerVillager model");
        }

        if (swapped > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }

        Debug.Log($"[SwapNPC] Done! Swapped {swapped} NPCs to DunmerVillager model with skeleton + animations");
    }
}
