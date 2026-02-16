using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Fixes building prefabs that are rotated incorrectly due to Blender export axis differences.
/// Rotates the mesh 90 degrees on X axis so they stand upright.
/// </summary>
public class FixBuildingRotations : EditorWindow
{
    private string prefabFolder = "Assets/Prefabs/Buildings";
    private bool snapToTerrain = true;
    private Vector3 rotationFix = new Vector3(-90f, 0f, 0f);
    
    [MenuItem("Tools/The Pale/Fix Building Rotations")]
    public static void ShowWindow()
    {
        GetWindow<FixBuildingRotations>("Fix Building Rotations");
    }
    
    void OnGUI()
    {
        GUILayout.Label("Fix Building Prefab Rotations", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        prefabFolder = EditorGUILayout.TextField("Prefab Folder", prefabFolder);
        rotationFix = EditorGUILayout.Vector3Field("Rotation Fix (Euler)", rotationFix);
        snapToTerrain = EditorGUILayout.Toggle("Snap To Terrain After", snapToTerrain);
        
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "This will modify prefabs by wrapping the mesh in a parent and applying rotation correction.\n\n" +
            "For Blender exports that come in sideways, try:\n" +
            "• X: -90 (if lying on back)\n" +
            "• X: 90 (if lying on front)", 
            MessageType.Info);
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("Preview (Log Only)"))
        {
            ProcessPrefabs(false);
        }
        
        if (GUILayout.Button("Fix All Building Prefabs"))
        {
            if (EditorUtility.DisplayDialog("Fix Prefabs", 
                "This will modify all prefabs in the folder. Continue?", 
                "Yes", "Cancel"))
            {
                ProcessPrefabs(true);
            }
        }
        
        GUILayout.Space(20);
        GUILayout.Label("Quick Actions", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Fix Selected Prefab Only"))
        {
            FixSelectedPrefab();
        }
        
        if (GUILayout.Button("Fix Scene Instances (Non-Destructive)"))
        {
            FixSceneInstances();
        }
        
        if (GUILayout.Button("Regenerate Town"))
        {
            RegenerateTown();
        }
    }
    
    void ProcessPrefabs(bool apply)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabFolder });
        int count = 0;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            
            if (prefab == null) continue;
            
            // Check if already has a RotationFix child marker
            if (prefab.transform.Find("_RotationFixed") != null)
            {
                Debug.Log($"[Skip] {path} - already fixed");
                continue;
            }
            
            count++;
            
            if (apply)
            {
                FixPrefab(path, prefab);
            }
            else
            {
                Debug.Log($"[Would Fix] {path}");
            }
        }
        
        if (apply)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[FixBuildingRotations] Fixed {count} prefabs");
        }
        else
        {
            Debug.Log($"[FixBuildingRotations] Would fix {count} prefabs");
        }
    }
    
    void FixPrefab(string path, GameObject prefab)
    {
        // Open prefab for editing
        string prefabPath = path;
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        
        if (prefabRoot == null) return;
        
        // Create wrapper object
        GameObject wrapper = new GameObject("MeshWrapper");
        wrapper.transform.SetParent(prefabRoot.transform, false);
        
        // Move all children to wrapper
        var children = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in prefabRoot.transform)
        {
            if (child != wrapper.transform)
                children.Add(child);
        }
        
        foreach (Transform child in children)
        {
            child.SetParent(wrapper.transform, true);
        }
        
        // Also move mesh renderers/filters on root to wrapper
        var meshFilter = prefabRoot.GetComponent<MeshFilter>();
        var meshRenderer = prefabRoot.GetComponent<MeshRenderer>();
        
        if (meshFilter != null || meshRenderer != null)
        {
            // Copy mesh components to wrapper
            if (meshFilter != null)
            {
                var newFilter = wrapper.AddComponent<MeshFilter>();
                newFilter.sharedMesh = meshFilter.sharedMesh;
                DestroyImmediate(meshFilter);
            }
            if (meshRenderer != null)
            {
                var newRenderer = wrapper.AddComponent<MeshRenderer>();
                newRenderer.sharedMaterials = meshRenderer.sharedMaterials;
                DestroyImmediate(meshRenderer);
            }
        }
        
        // Apply rotation to wrapper
        wrapper.transform.localRotation = Quaternion.Euler(rotationFix);
        
        // Add marker
        var marker = new GameObject("_RotationFixed");
        marker.transform.SetParent(prefabRoot.transform, false);
        marker.hideFlags = HideFlags.HideInHierarchy;
        
        // Save prefab
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
        
        Debug.Log($"[Fixed] {path}");
    }
    
    void FixSelectedPrefab()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            EditorUtility.DisplayDialog("Error", "No object selected", "OK");
            return;
        }
        
        string path = AssetDatabase.GetAssetPath(selected);
        if (string.IsNullOrEmpty(path))
        {
            // It's a scene instance, not a prefab asset
            // Just rotate it directly
            Undo.RecordObject(selected.transform, "Fix Rotation");
            selected.transform.rotation *= Quaternion.Euler(rotationFix);
            Debug.Log($"[Fixed Scene Instance] {selected.name}");
            return;
        }
        
        FixPrefab(path, selected);
        AssetDatabase.SaveAssets();
    }
    
    void FixSceneInstances()
    {
        // Find all buildings in scene and fix their rotation
        var generators = Object.FindObjectsByType<SimpleTownGenerator>(FindObjectsSortMode.None);
        int count = 0;
        
        foreach (var gen in generators)
        {
            foreach (Transform child in gen.transform)
            {
                if (child.name.StartsWith("Town_"))
                {
                    foreach (Transform building in child)
                    {
                        if (building.name.StartsWith("Building_"))
                        {
                            Undo.RecordObject(building, "Fix Building Rotation");
                            building.rotation *= Quaternion.Euler(rotationFix);
                            count++;
                        }
                    }
                }
            }
        }
        
        // Also check for TownGenerator
        var townGens = Object.FindObjectsByType<TownGenerator>(FindObjectsSortMode.None);
        foreach (var gen in townGens)
        {
            foreach (Transform child in gen.transform)
            {
                if (child.name.Contains("Town") || child.name.Contains("Building"))
                {
                    Undo.RecordObject(child, "Fix Building Rotation");
                    child.rotation *= Quaternion.Euler(rotationFix);
                    count++;
                }
            }
        }
        
        // Find any object with "Building" in name
        var allBuildings = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (var t in allBuildings)
        {
            if (t.name.Contains("Building") && !t.name.StartsWith("Building_"))
            {
                // Check if it looks like a tipped over building (rotation not near zero on X or Z)
                Vector3 euler = t.rotation.eulerAngles;
                if (Mathf.Abs(euler.x) > 45 || Mathf.Abs(euler.z) > 45 ||
                    Mathf.Abs(euler.x - 90) < 45 || Mathf.Abs(euler.x - 270) < 45)
                {
                    Undo.RecordObject(t, "Fix Building Rotation");
                    t.rotation = Quaternion.Euler(0, euler.y, 0);
                    count++;
                }
            }
        }
        
        Debug.Log($"[FixBuildingRotations] Fixed {count} scene instances");
    }
    
    void RegenerateTown()
    {
        var generators = Object.FindObjectsByType<SimpleTownGenerator>(FindObjectsSortMode.None);
        foreach (var gen in generators)
        {
            gen.ClearTown();
            gen.GenerateTown();
        }
        Debug.Log($"[FixBuildingRotations] Regenerated {generators.Length} towns");
    }
}
