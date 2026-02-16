using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Editor script to set up the Hostile Villager Animator Controller.
/// Run via menu: ThePale > Setup Hostile Villager Animator
/// </summary>
public class HostileVillagerAnimatorSetup : Editor
{
    [MenuItem("ThePale/Setup Hostile Villager Animator")]
    public static void SetupAnimator()
    {
        string controllerPath = "Assets/Characters/DunmerVillager/VillagerController.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        
        if (controller == null)
        {
            Debug.LogError("Could not find VillagerController at: " + controllerPath);
            return;
        }
        
        // Add parameters if they don't exist
        AddParameterIfMissing(controller, "IsWalking", AnimatorControllerParameterType.Bool);
        AddParameterIfMissing(controller, "IsHostile", AnimatorControllerParameterType.Bool);
        AddParameterIfMissing(controller, "Attack", AnimatorControllerParameterType.Trigger);
        AddParameterIfMissing(controller, "TakeHit", AnimatorControllerParameterType.Trigger);
        AddParameterIfMissing(controller, "Die", AnimatorControllerParameterType.Trigger);
        AddParameterIfMissing(controller, "IsDead", AnimatorControllerParameterType.Bool);
        
        Debug.Log("Added animator parameters. Now import the animation clips from Assets/Animations/Villager/ folder.");
        Debug.Log("Required animations: Breathing Idle, Walking, Punching or Hook Punch, Zombie Reaction Hit, Death");
        
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        
        Debug.Log("Hostile Villager Animator parameters setup complete!");
    }
    
    static void AddParameterIfMissing(AnimatorController controller, string paramName, AnimatorControllerParameterType type)
    {
        foreach (var param in controller.parameters)
        {
            if (param.name == paramName)
            {
                Debug.Log($"Parameter '{paramName}' already exists");
                return;
            }
        }
        
        controller.AddParameter(paramName, type);
        Debug.Log($"Added parameter: {paramName} ({type})");
    }
}
