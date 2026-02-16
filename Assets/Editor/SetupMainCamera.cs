using UnityEngine;
using UnityEditor;

public class SetupMainCamera : EditorWindow
{
    [MenuItem("Tools/Fix Duplicate Audio Listeners")]
    static void FixAudioListeners()
    {
        AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        Debug.Log($"[FixAudioListeners] Found {listeners.Length} audio listeners");
        
        bool foundMainCamera = false;
        foreach (var listener in listeners)
        {
            if (listener.gameObject.CompareTag("MainCamera"))
            {
                if (!foundMainCamera)
                {
                    foundMainCamera = true;
                    Debug.Log($"[FixAudioListeners] Keeping AudioListener on {listener.gameObject.name}");
                }
                else
                {
                    Debug.Log($"[FixAudioListeners] Removing duplicate AudioListener from {listener.gameObject.name}");
                    Object.DestroyImmediate(listener);
                }
            }
            else
            {
                Debug.Log($"[FixAudioListeners] Removing AudioListener from non-main camera: {listener.gameObject.name}");
                Object.DestroyImmediate(listener);
            }
        }
        
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }
    
    [MenuItem("Tools/Setup Main Camera at Player Spawn")]
    static void CreateMainCamera()
    {
        // Find PlayerSpawn
        GameObject playerSpawn = GameObject.Find("PlayerSpawn");
        Vector3 spawnPos = playerSpawn != null ? playerSpawn.transform.position : new Vector3(1582.3f, 29.48f, 1600f);
        
        // Check if Main Camera already exists
        Camera existingCam = Camera.main;
        if (existingCam != null)
        {
            Debug.Log("[SetupMainCamera] Main Camera already exists, updating position");
            existingCam.transform.position = spawnPos + new Vector3(0, 2f, 0);
            return;
        }
        
        // Create new camera
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        camObj.AddComponent<AudioListener>();
        
        // Position at player spawn, slightly elevated
        camObj.transform.position = spawnPos + new Vector3(0, 2f, 0);
        camObj.transform.rotation = Quaternion.Euler(0, 0, 0);
        
        // Configure camera
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1000f;
        cam.fieldOfView = 60f;
        cam.targetDisplay = 0;
        
        Debug.Log($"[SetupMainCamera] Created Main Camera at {camObj.transform.position}");
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }
    
    [MenuItem("Tools/Apply Dunmer Skin Material")]
    static void ApplyDunmerSkin()
    {
        // Refresh asset database first
        AssetDatabase.Refresh();
        
        // Find Dunmer mesh
        GameObject dunmer = GameObject.Find("DunmerVillager");
        if (dunmer == null)
        {
            Debug.LogError("[ApplyDunmerSkin] DunmerVillager not found!");
            return;
        }
        
        // Try to load texture
        string texPath = "Assets/Textures/Characters/DunmerSkin.png";
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        
        // Find or create material
        string matPath = "Assets/Materials/DunmerSkin.mat";
        Material dunmerMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        
        if (dunmerMat == null)
        {
            // Create new material
            dunmerMat = new Material(Shader.Find("Standard"));
            dunmerMat.name = "DunmerSkin";
            
            // Save material first
            if (!System.IO.Directory.Exists("Assets/Materials"))
                System.IO.Directory.CreateDirectory("Assets/Materials");
            AssetDatabase.CreateAsset(dunmerMat, matPath);
        }
        
        // Update material with texture
        if (tex != null)
        {
            dunmerMat.mainTexture = tex;
            dunmerMat.SetFloat("_Smoothness", 0f);
            dunmerMat.SetFloat("_Metallic", 0f);
            Debug.Log("[ApplyDunmerSkin] Applied texture: " + texPath);
        }
        else
        {
            // Set a grayish-blue skin color for Dunmer
            dunmerMat.color = new Color(0.45f, 0.5f, 0.55f, 1f);
            Debug.LogWarning("[ApplyDunmerSkin] Texture not found at " + texPath + ", using default Dunmer skin color");
        }
        
        EditorUtility.SetDirty(dunmerMat);
        AssetDatabase.SaveAssets();
        Debug.Log("[ApplyDunmerSkin] Material saved: " + matPath);
        
        // Apply to all SkinnedMeshRenderers in hierarchy
        SkinnedMeshRenderer[] renderers = dunmer.GetComponentsInChildren<SkinnedMeshRenderer>();
        int count = 0;
        foreach (var renderer in renderers)
        {
            // Only apply to body/skin meshes (Dunmer, Nose, Mouth), not eyes
            string lowerName = renderer.name.ToLower();
            if (!lowerName.Contains("eye"))
            {
                renderer.sharedMaterial = dunmerMat;
                count++;
                Debug.Log("[ApplyDunmerSkin] Applied to: " + renderer.name);
            }
        }
        
        Debug.Log($"[ApplyDunmerSkin] Applied material to {count} mesh renderers");
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }
}
