using UnityEngine;
using UnityEditor;

public class DebugSceneNPCs : Editor
{
    [MenuItem("Tools/The Pale/Debug Scene NPCs")]
    public static void DebugNPCs()
    {
        // List all root objects
        var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        Debug.Log($"[DEBUG] Root objects ({roots.Length}):");
        foreach (var root in roots)
            Debug.Log($"  ROOT: {root.name} (active={root.activeSelf})");

        // Find all Animators
        var animators = Object.FindObjectsOfType<Animator>(true);
        Debug.Log($"\n[DEBUG] All Animators ({animators.Length}):");
        foreach (var anim in animators)
        {
            var ctrl = anim.runtimeAnimatorController;
            var avatar = anim.avatar;
            bool hasParams = ctrl != null && anim.parameterCount > 0;
            Debug.Log($"  {anim.gameObject.name}: controller={ctrl?.name ?? "NULL"}, avatar={avatar?.name ?? "NULL"}, enabled={anim.enabled}, params={anim.parameterCount}, playing={anim.GetCurrentAnimatorStateInfo(0).shortNameHash}");
            
            // Check if this animator has the IsWalking param
            if (ctrl != null)
            {
                for (int i = 0; i < anim.parameterCount; i++)
                {
                    var p = anim.GetParameter(i);
                    if (p.name == "IsWalking")
                    {
                        Debug.Log($"    IsWalking = {anim.GetBool("IsWalking")}");
                    }
                }
            }
        }

        // Find all HostileVillagerAI
        var allAI = Object.FindObjectsOfType<HostileVillagerAI>(true);
        Debug.Log($"\n[DEBUG] All HostileVillagerAI ({allAI.Length}):");
        foreach (var ai in allAI)
        {
            Debug.Log($"  {ai.gameObject.name}: state={ai.CurrentState}, animator={(ai.animator != null ? ai.animator.gameObject.name : "NULL")}, useVillageSchedule={ai.useVillageSchedule}");
        }

        // Find all VillagerWander
        var wanders = Object.FindObjectsOfType<VillagerWander>(true);
        Debug.Log($"\n[DEBUG] All VillagerWander ({wanders.Length}):");
        foreach (var w in wanders)
        {
            Debug.Log($"  {w.gameObject.name}: enabled={w.enabled}, animator={(w.animator != null ? w.animator.gameObject.name : "NULL")}");
        }

        // Check children of spawned NPCs
        foreach (var ai in allAI)
        {
            var go = ai.gameObject;
            int childCount = go.transform.childCount;
            Debug.Log($"\n[DEBUG] {go.name} children ({childCount}):");
            for (int i = 0; i < Mathf.Min(childCount, 5); i++)
            {
                var child = go.transform.GetChild(i);
                var smr = child.GetComponent<SkinnedMeshRenderer>();
                var mr = child.GetComponent<MeshRenderer>();
                Debug.Log($"  child: {child.name}, SMR={smr != null}, MR={mr != null}");
            }
        }
    }
}
