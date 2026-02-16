using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;

public class SetupVillagerAnimations
{
    private const string CharacterPath = "Assets/Characters/DunmerVillager";
    private const string AnimationsPath = "Assets/Characters/DunmerVillager/Animations";
    
    [MenuItem("Tools/Setup Villager Animations")]
    public static void Setup()
    {
        Debug.Log("=== Setting up Villager Animations ===");
        
        // 1. Create Animator Controller
        string controllerPath = $"{CharacterPath}/VillagerController.controller";
        
        // Delete old one if exists
        if (File.Exists(Application.dataPath.Replace("Assets", "") + controllerPath))
        {
            AssetDatabase.DeleteAsset(controllerPath);
        }
        
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        
        // 2. Add parameters
        controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
        
        // 3. Get the base layer state machine
        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;
        
        // 4. Load animation clips from FBX files
        AnimationClip idleClip = LoadAnimationClip("Breathing Idle");
        AnimationClip walkClip = LoadAnimationClip("Walking");
        
        if (idleClip == null)
        {
            Debug.LogWarning("Could not find Breathing Idle clip, trying Happy Idle...");
            idleClip = LoadAnimationClip("Happy Idle");
        }
        
        if (idleClip == null)
        {
            Debug.LogWarning("Could not find any idle clip, trying Ready Idle...");
            idleClip = LoadAnimationClip("Ready Idle");
        }
        
        // 5. Create states
        AnimatorState idleState = rootStateMachine.AddState("Idle", new Vector3(300, 50, 0));
        AnimatorState walkState = rootStateMachine.AddState("Walk", new Vector3(300, 150, 0));
        
        if (idleClip != null)
        {
            idleState.motion = idleClip;
            Debug.Log($"Assigned idle clip: {idleClip.name}");
        }
        else
        {
            Debug.LogError("No idle animation clip found!");
        }
        
        if (walkClip != null)
        {
            walkState.motion = walkClip;
            Debug.Log($"Assigned walk clip: {walkClip.name}");
        }
        else
        {
            Debug.LogError("No walk animation clip found!");
        }
        
        // 6. Set default state
        rootStateMachine.defaultState = idleState;
        
        // 7. Create transitions
        // Idle -> Walk (when IsWalking = true)
        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");
        toWalk.duration = 0.25f;
        toWalk.hasExitTime = false;
        
        // Walk -> Idle (when IsWalking = false)
        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");
        toIdle.duration = 0.25f;
        toIdle.hasExitTime = false;
        
        // 8. Save the controller
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        
        // 9. Find and assign to DunmerVillager
        GameObject villager = GameObject.Find("DunmerVillager");
        if (villager != null)
        {
            Animator animator = villager.GetComponent<Animator>();
            if (animator == null)
            {
                animator = villager.AddComponent<Animator>();
            }
            animator.runtimeAnimatorController = controller;
            
            // Also set the avatar from the model if available
            string modelPath = $"{CharacterPath}/T-Pose.fbx";
            GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelPrefab != null)
            {
                Animator modelAnimator = modelPrefab.GetComponent<Animator>();
                if (modelAnimator != null && modelAnimator.avatar != null)
                {
                    animator.avatar = modelAnimator.avatar;
                    Debug.Log("Assigned avatar from T-Pose model");
                }
            }
            
            Debug.Log("Assigned Animator Controller to DunmerVillager");
            EditorUtility.SetDirty(villager);
        }
        else
        {
            Debug.LogWarning("DunmerVillager not found in scene!");
        }
        
        Debug.Log("=== Villager Animation Setup Complete ===");
    }
    
    static AnimationClip LoadAnimationClip(string name)
    {
        string path = $"{AnimationsPath}/{name}.fbx";
        
        // Load all assets from the FBX
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        
        foreach (Object asset in assets)
        {
            // Find the animation clip (not the preview clip)
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                Debug.Log($"Found clip '{clip.name}' in {name}.fbx");
                return clip;
            }
        }
        
        Debug.LogWarning($"No animation clip found in {path}");
        return null;
    }
    
    [MenuItem("Tools/Bake NavMesh")]
    public static void BakeNavMesh()
    {
        // Mark Ground as navigation static
        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.NavigationStatic);
            Debug.Log("Marked Ground as Navigation Static");
        }
        
        // Trigger navmesh bake
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
        Debug.Log("NavMesh baked!");
    }
    
    [MenuItem("Tools/Extract Materials From Model")]
    public static void ExtractMaterials()
    {
        string modelPath = $"{CharacterPath}/T-Pose.fbx";
        string materialsFolder = $"{CharacterPath}/Materials";
        string texturesFolder = $"{CharacterPath}/Textures";
        
        // Create folders if they don't exist
        if (!AssetDatabase.IsValidFolder(materialsFolder))
        {
            AssetDatabase.CreateFolder(CharacterPath, "Materials");
        }
        if (!AssetDatabase.IsValidFolder(texturesFolder))
        {
            AssetDatabase.CreateFolder(CharacterPath, "Textures");
        }
        
        // Get the model importer
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer != null)
        {
            // Extract textures
            importer.ExtractTextures(texturesFolder);
            
            // Set material location to external
            importer.materialLocation = ModelImporterMaterialLocation.External;
            importer.SaveAndReimport();
            
            Debug.Log("Extracted textures and materials from T-Pose.fbx");
        }
        else
        {
            Debug.LogError($"Could not find model at {modelPath}");
        }
        
        AssetDatabase.Refresh();
    }
}
