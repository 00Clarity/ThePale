using UnityEngine;
using UnityEditor;
using System.IO;

public class CreateVillagerPrefab
{
    [MenuItem("Tools/Create Villager Prefab")]
    static void CreatePrefab()
    {
        // Find the DunmerVillager in scene
        GameObject villager = GameObject.Find("DunmerVillager");
        
        if (villager == null)
        {
            // Try other common names
            villager = GameObject.Find("Dunmer Villager");
            if (villager == null)
                villager = GameObject.Find("HostileVillager");
            if (villager == null)
                villager = GameObject.Find("Villager");
        }
        
        if (villager == null)
        {
            Debug.LogError("[CreateVillagerPrefab] Could not find villager in scene! Looking for: DunmerVillager, Dunmer Villager, HostileVillager, Villager");
            
            // List root objects to help debug
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            Debug.Log("Root objects in scene:");
            foreach (var obj in roots)
            {
                Debug.Log($"  - {obj.name}");
                // Check first level children
                foreach (Transform child in obj.transform)
                {
                    Debug.Log($"      - {child.name}");
                }
            }
            return;
        }
        
        // Ensure Prefabs folder exists
        string prefabFolder = "Assets/Prefabs/Characters";
        if (!Directory.Exists(prefabFolder))
        {
            Directory.CreateDirectory(prefabFolder);
            AssetDatabase.Refresh();
        }
        
        // Create the prefab
        string prefabPath = $"{prefabFolder}/DunmerVillager.prefab";
        
        // Check if prefab already exists
        bool prefabExists = File.Exists(prefabPath);
        
        // Save as prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
            villager, 
            prefabPath, 
            InteractionMode.UserAction
        );
        
        if (prefab != null)
        {
            if (prefabExists)
                Debug.Log($"[CreateVillagerPrefab] Updated existing prefab: {prefabPath}");
            else
                Debug.Log($"[CreateVillagerPrefab] Created new prefab: {prefabPath}");
            
            Debug.Log("Components on prefab:");
            foreach (var comp in prefab.GetComponents<Component>())
            {
                Debug.Log($"  - {comp.GetType().Name}");
            }
            
            // Select the prefab in project
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }
        else
        {
            Debug.LogError("[CreateVillagerPrefab] Failed to create prefab!");
        }
    }
    
    [MenuItem("Tools/Spawn Villager From Prefab")]
    static void SpawnFromPrefab()
    {
        string prefabPath = "Assets/Prefabs/Characters/DunmerVillager.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        
        if (prefab == null)
        {
            Debug.LogError($"[SpawnVillager] No prefab found at {prefabPath}. Create it first with Tools > Create Villager Prefab");
            return;
        }
        
        // Spawn in front of scene camera
        Vector3 spawnPos = Vector3.zero;
        if (SceneView.lastActiveSceneView != null)
        {
            spawnPos = SceneView.lastActiveSceneView.camera.transform.position + 
                       SceneView.lastActiveSceneView.camera.transform.forward * 5f;
            spawnPos.y = 0; // Ground level
        }
        
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = spawnPos;
        instance.name = "DunmerVillager_" + Random.Range(100, 999);
        
        Selection.activeGameObject = instance;
        
        Debug.Log($"[SpawnVillager] Spawned {instance.name} at {spawnPos}");
    }
}
