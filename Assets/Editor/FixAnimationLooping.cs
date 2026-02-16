using UnityEngine;
using UnityEditor;
using System.IO;

public class FixAnimationLooping
{
    [MenuItem("Tools/Fix Animation Looping")]
    public static void FixLooping()
    {
        string[] animFiles = new string[] {
            "Assets/Characters/DunmerVillager/Animations/Walking.fbx",
            "Assets/Characters/DunmerVillager/Animations/Breathing Idle.fbx",
            "Assets/Characters/DunmerVillager/Animations/Happy Idle.fbx",
            "Assets/Characters/DunmerVillager/Animations/Ready Idle.fbx"
        };
        
        foreach (string path in animFiles)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null)
            {
                ModelImporterClipAnimation[] clips = importer.clipAnimations;
                
                // If no custom clips, get defaults
                if (clips == null || clips.Length == 0)
                {
                    clips = importer.defaultClipAnimations;
                }
                
                bool changed = false;
                foreach (var clip in clips)
                {
                    if (!clip.loopTime)
                    {
                        clip.loopTime = true;
                        changed = true;
                        Debug.Log($"Set {clip.name} in {Path.GetFileName(path)} to loop");
                    }
                }
                
                if (changed)
                {
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
        }
        
        Debug.Log("Animation looping fix complete!");
    }
    
    [MenuItem("Tools/Bake NavMesh Simple")]
    public static void BakeNavMeshSimple()
    {
        // Mark ground as static
        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.NavigationStatic);
            Debug.Log("Ground marked as Navigation Static");
        }
        
        // Build navmesh
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
        Debug.Log("NavMesh built!");
    }
}
