using UnityEngine;
using UnityEditor;

public class FixAnimationRootMotion
{
    [MenuItem("Tools/Fix Animation Root Motion")]
    public static void FixRootMotion()
    {
        string[] animFiles = new string[] {
            "Assets/Characters/DunmerVillager/Animations/Walking.fbx",
            "Assets/Characters/DunmerVillager/Animations/Breathing Idle.fbx",
            "Assets/Characters/DunmerVillager/Animations/Happy Idle.fbx",
            "Assets/Characters/DunmerVillager/Animations/Ready Idle.fbx",
            "Assets/Characters/DunmerVillager/Animations/Start Walking.fbx"
        };
        
        foreach (string path in animFiles)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            
            // Get clip animations
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }
            
            bool changed = false;
            foreach (var clip in clips)
            {
                // Bake root motion into pose (prevents movement from animation)
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
                
                // Loop the animations
                clip.loopTime = true;
                clip.loopPose = true;
                
                changed = true;
                Debug.Log($"Fixed root motion for {clip.name} in {System.IO.Path.GetFileName(path)}");
            }
            
            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }
        
        Debug.Log("Root motion fix complete!");
    }
}
