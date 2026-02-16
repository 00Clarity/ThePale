using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;

/// <summary>
/// Sets up the VillagerController animator with proper parameters and transitions.
/// Run via Tools > Setup Villager Animator
/// </summary>
public class VillagerAnimatorSetup : MonoBehaviour
{
    [MenuItem("Tools/Setup Villager Animator")]
    public static void SetupAnimator()
    {
        string controllerPath = "Assets/Characters/DunmerVillager/VillagerController.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        
        if (controller == null)
        {
            Debug.LogError($"Could not find animator controller at {controllerPath}");
            return;
        }
        
        // Add parameters if they don't exist
        AddParameterIfMissing(controller, "Attack", AnimatorControllerParameterType.Trigger);
        AddParameterIfMissing(controller, "TakeHit", AnimatorControllerParameterType.Trigger);
        AddParameterIfMissing(controller, "Die", AnimatorControllerParameterType.Trigger);
        AddParameterIfMissing(controller, "IsDead", AnimatorControllerParameterType.Bool);
        AddParameterIfMissing(controller, "IsWalking", AnimatorControllerParameterType.Bool);
        AddParameterIfMissing(controller, "IsHostile", AnimatorControllerParameterType.Bool);
        
        // Get the base layer
        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;
        
        // Find or load animation clips
        string animPath = "Assets/Characters/DunmerVillager/Animations/";
        AnimationClip boxingClip = LoadClipFromFBX(animPath + "Boxing.fbx");
        AnimationClip hitClip = LoadClipFromFBX(animPath + "Zombie Reaction Hit.fbx");
        AnimationClip idleClip = LoadClipFromFBX(animPath + "Breathing Idle.fbx");
        AnimationClip walkClip = LoadClipFromFBX(animPath + "Walking.fbx");
        
        // Find existing states or create new ones
        AnimatorState idleState = FindOrCreateState(rootStateMachine, "Idle", idleClip);
        AnimatorState walkState = FindOrCreateState(rootStateMachine, "Walk", walkClip);
        AnimatorState attackState = FindOrCreateState(rootStateMachine, "Attack", boxingClip);
        AnimatorState hitState = FindOrCreateState(rootStateMachine, "TakeHit", hitClip);
        AnimatorState deadState = FindOrCreateState(rootStateMachine, "Dead", hitClip); // Use hit as death for now
        
        // Set default state
        rootStateMachine.defaultState = idleState;
        
        // Clear existing transitions from Any State to avoid duplicates
        // (We'll add fresh ones)
        
        // Attack transition (Any State -> Attack on Attack trigger)
        var attackTrans = rootStateMachine.AddAnyStateTransition(attackState);
        attackTrans.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        attackTrans.duration = 0.1f;
        attackTrans.hasExitTime = false;
        
        // Hit transition (Any State -> TakeHit on TakeHit trigger)
        var hitTrans = rootStateMachine.AddAnyStateTransition(hitState);
        hitTrans.AddCondition(AnimatorConditionMode.If, 0, "TakeHit");
        hitTrans.duration = 0.1f;
        hitTrans.hasExitTime = false;
        
        // Death transition (Any State -> Dead on Die trigger)
        var dieTrans = rootStateMachine.AddAnyStateTransition(deadState);
        dieTrans.AddCondition(AnimatorConditionMode.If, 0, "Die");
        dieTrans.duration = 0.1f;
        dieTrans.hasExitTime = false;
        
        // Idle <-> Walk transitions
        var toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");
        toWalk.duration = 0.2f;
        toWalk.hasExitTime = false;
        
        var toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");
        toIdle.duration = 0.2f;
        toIdle.hasExitTime = false;
        
        // Attack -> Idle (after attack finishes)
        var attackToIdle = attackState.AddTransition(idleState);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.9f;
        attackToIdle.duration = 0.1f;
        
        // Hit -> Idle (after hit finishes)
        var hitToIdle = hitState.AddTransition(idleState);
        hitToIdle.hasExitTime = true;
        hitToIdle.exitTime = 0.9f;
        hitToIdle.duration = 0.1f;
        
        // Dead state stays (no exit)
        
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        
        Debug.Log("[VillagerAnimatorSetup] Animator controller configured successfully!");
        Debug.Log("Parameters added: Attack, TakeHit, Die, IsDead, IsWalking, IsHostile");
        Debug.Log("States: Idle, Walk, Attack, TakeHit, Dead");
    }
    
    static void AddParameterIfMissing(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (!controller.parameters.Any(p => p.name == name))
        {
            controller.AddParameter(name, type);
            Debug.Log($"Added parameter: {name}");
        }
    }
    
    static AnimatorState FindOrCreateState(AnimatorStateMachine stateMachine, string name, AnimationClip clip)
    {
        // Check if state exists
        foreach (var state in stateMachine.states)
        {
            if (state.state.name == name)
            {
                if (clip != null) state.state.motion = clip;
                return state.state;
            }
        }
        
        // Create new state
        AnimatorState newState = stateMachine.AddState(name);
        if (clip != null) newState.motion = clip;
        return newState;
    }
    
    static AnimationClip LoadClipFromFBX(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var asset in assets)
        {
            if (asset is AnimationClip clip && !clip.name.Contains("__preview__"))
            {
                return clip;
            }
        }
        Debug.LogWarning($"No animation clip found in {fbxPath}");
        return null;
    }
}
