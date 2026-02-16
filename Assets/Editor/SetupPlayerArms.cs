using UnityEngine;
using UnityEditor;

public class SetupPlayerArms : EditorWindow
{
    [MenuItem("Tools/Setup Player Arms (First Person)")]
    static void Setup()
    {
        // Find main camera
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogError("[SetupPlayerArms] No Main Camera found! Create one first.");
            return;
        }
        
        // Check if arms already exist
        Transform existingArms = mainCam.transform.Find("PlayerArms");
        if (existingArms != null)
        {
            Debug.Log("[SetupPlayerArms] PlayerArms already exists on camera. Selecting it.");
            Selection.activeGameObject = existingArms.gameObject;
            return;
        }
        
        // Find the player arms model
        string[] searchPaths = {
            "Assets/ThePale/Characters/player_arms.fbx",
            "Assets/Models/ThePale/characters/asset01_player_arms.fbx",
            "Assets/Characters/player_arms.fbx"
        };
        
        GameObject armsPrefab = null;
        string foundPath = null;
        
        foreach (string path in searchPaths)
        {
            armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (armsPrefab != null)
            {
                foundPath = path;
                break;
            }
        }
        
        if (armsPrefab == null)
        {
            Debug.LogError("[SetupPlayerArms] Could not find player_arms.fbx! Searched paths:\n" + 
                string.Join("\n", searchPaths));
            return;
        }
        
        Debug.Log($"[SetupPlayerArms] Found arms model at: {foundPath}");
        
        // Instantiate arms as child of camera
        GameObject armsInstance = (GameObject)PrefabUtility.InstantiatePrefab(armsPrefab);
        armsInstance.name = "PlayerArms";
        armsInstance.transform.SetParent(mainCam.transform);
        
        // Position in front of camera (first-person view)
        armsInstance.transform.localPosition = Vector3.zero;
        armsInstance.transform.localRotation = Quaternion.identity;
        armsInstance.transform.localScale = Vector3.one;
        
        // Setup individual arm transforms
        SetupArmTransforms(armsInstance.transform);
        
        // Add PlayerArms script
        PlayerArms armsScript = armsInstance.GetComponent<PlayerArms>();
        if (armsScript == null)
        {
            armsScript = armsInstance.AddComponent<PlayerArms>();
        }
        
        // Configure script
        armsScript.idlePosition = new Vector3(0f, -0.3f, 0.4f);
        armsScript.punchDistance = 0.4f;
        armsScript.punchSpeed = 12f;
        armsScript.punchRange = 2.5f;
        
        // Set layer to avoid self-intersection issues (optional)
        // armsInstance.layer = LayerMask.NameToLayer("Player");
        
        Debug.Log("[SetupPlayerArms] Player arms set up successfully!");
        Debug.Log("- Parented to Main Camera");
        Debug.Log("- Added PlayerArms script");
        Debug.Log("- Left-click to punch!");
        
        // Select the new object
        Selection.activeGameObject = armsInstance;
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }
    
    static void SetupArmTransforms(Transform armsRoot)
    {
        // Left arm transform (from user's setup)
        Transform leftArm = armsRoot.Find("PlayerArm_L");
        if (leftArm == null) leftArm = FindChildContaining(armsRoot, "Arm_L");
        if (leftArm == null) leftArm = FindChildContaining(armsRoot, "Left");
        
        if (leftArm != null)
        {
            leftArm.localPosition = new Vector3(-3.73f, -2.21f, -1.58f);
            leftArm.localRotation = Quaternion.Euler(-147.67f, 0f, 0f);
            leftArm.localScale = Vector3.one;
            Debug.Log($"[SetupPlayerArms] Left arm positioned: {leftArm.name}");
        }
        
        // Right arm transform
        Transform rightArm = armsRoot.Find("PlayerArm_R");
        if (rightArm == null) rightArm = FindChildContaining(armsRoot, "Arm_R");
        if (rightArm == null) rightArm = FindChildContaining(armsRoot, "Right");
        
        if (rightArm != null)
        {
            rightArm.localPosition = new Vector3(3.68f, -2.18f, -1.72f);
            rightArm.localRotation = Quaternion.Euler(-32.9f, -179.2f, 175.09f);
            rightArm.localScale = Vector3.one;
            Debug.Log($"[SetupPlayerArms] Right arm positioned: {rightArm.name}");
        }
        
        if (leftArm == null && rightArm == null)
        {
            Debug.LogWarning("[SetupPlayerArms] Could not find individual arm objects. Looking for children...");
            foreach (Transform child in armsRoot)
            {
                Debug.Log($"  Found child: {child.name}");
            }
        }
    }
    
    static Transform FindChildContaining(Transform parent, string substring)
    {
        foreach (Transform child in parent)
        {
            if (child.name.ToLower().Contains(substring.ToLower()))
                return child;
        }
        return null;
    }
    
    [MenuItem("Tools/Reposition Player Arms")]
    static void RepositionArms()
    {
        // Find existing arms in scene
        GameObject arms = GameObject.Find("PlayerArms");
        if (arms == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
                arms = mainCam.transform.Find("PlayerArms")?.gameObject;
        }
        
        if (arms == null)
        {
            Debug.LogError("[SetupPlayerArms] No PlayerArms found in scene!");
            return;
        }
        
        SetupArmTransforms(arms.transform);
        
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        
        Debug.Log("[SetupPlayerArms] Arms repositioned!");
    }
    
    [MenuItem("Tools/Create Arms Animation Controller")]
    static void CreateAnimController()
    {
        string controllerPath = "Assets/Animations/PlayerArmsController.controller";
        
        // Check if directory exists
        if (!System.IO.Directory.Exists("Assets/Animations"))
            System.IO.Directory.CreateDirectory("Assets/Animations");
        
        // Create animator controller
        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        
        // Add parameters
        controller.AddParameter("IsPunching", AnimatorControllerParameterType.Bool);
        controller.AddParameter("PunchTrigger", AnimatorControllerParameterType.Trigger);
        
        // Get the root state machine
        var rootStateMachine = controller.layers[0].stateMachine;
        
        // Create states (we'll use script-based animation, but this is the structure)
        var idleState = rootStateMachine.AddState("Idle");
        var punchState = rootStateMachine.AddState("Punch");
        
        // Set idle as default
        rootStateMachine.defaultState = idleState;
        
        // Add transitions
        var toPunch = idleState.AddTransition(punchState);
        toPunch.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "PunchTrigger");
        toPunch.duration = 0.1f;
        toPunch.hasExitTime = false;
        
        var toIdle = punchState.AddTransition(idleState);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 0.9f;
        toIdle.duration = 0.1f;
        
        AssetDatabase.SaveAssets();
        
        Debug.Log($"[SetupPlayerArms] Created animator controller at: {controllerPath}");
        Debug.Log("Note: The PlayerArms script handles animation procedurally - this controller is optional.");
    }
}
