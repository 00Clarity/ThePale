using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor tools to set up test levels and player.
/// </summary>
public static class LevelSetup
{
    [MenuItem("Tools/THE PALE/Setup Test Level")]
    public static void SetupTestLevel()
    {
        // Create ground
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(10, 1, 10); // 100x100 units
        ground.layer = LayerMask.NameToLayer("Default"); // Use Default for now
        
        // Create walls to prevent falling off
        CreateWall("Wall_North", new Vector3(0, 2.5f, 50), new Vector3(100, 5, 1));
        CreateWall("Wall_South", new Vector3(0, 2.5f, -50), new Vector3(100, 5, 1));
        CreateWall("Wall_East", new Vector3(50, 2.5f, 0), new Vector3(1, 5, 100));
        CreateWall("Wall_West", new Vector3(-50, 2.5f, 0), new Vector3(1, 5, 100));
        
        // Create some obstacles for navigation testing
        CreateObstacle("Obstacle_1", new Vector3(5, 0.5f, 5), new Vector3(2, 1, 2));
        CreateObstacle("Obstacle_2", new Vector3(-8, 1f, 3), new Vector3(3, 2, 3));
        CreateObstacle("Obstacle_3", new Vector3(0, 0.25f, -10), new Vector3(5, 0.5f, 2));
        
        // Create ramp for testing slopes
        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = "Ramp";
        ramp.transform.position = new Vector3(-5, 0.5f, -5);
        ramp.transform.localScale = new Vector3(4, 1, 8);
        ramp.transform.rotation = Quaternion.Euler(15, 0, 0);
        
        Debug.Log("[LevelSetup] Test level created!");
    }
    
    [MenuItem("Tools/THE PALE/Create Player")]
    public static void CreatePlayer()
    {
        // Check if player already exists
        GameObject existingPlayer = GameObject.Find("Player");
        if (existingPlayer != null)
        {
            Debug.LogWarning("[LevelSetup] Player already exists! Delete it first.");
            Selection.activeGameObject = existingPlayer;
            return;
        }
        
        // Create player root
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(0, 1, 0);
        player.tag = "Player";
        
        // Add CharacterController
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0, 0.9f, 0);
        
        // Add PlayerController script
        player.AddComponent<PlayerController>();
        
        // Create camera holder (at eye level)
        GameObject cameraHolder = new GameObject("CameraHolder");
        cameraHolder.transform.SetParent(player.transform);
        cameraHolder.transform.localPosition = new Vector3(0, 1.6f, 0); // Eye height
        
        // Create camera
        GameObject cameraObj = new GameObject("PlayerCamera");
        cameraObj.transform.SetParent(cameraHolder.transform);
        cameraObj.transform.localPosition = Vector3.zero;
        cameraObj.transform.localRotation = Quaternion.identity;
        
        Camera cam = cameraObj.AddComponent<Camera>();
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 500f;
        
        // Add audio listener
        cameraObj.AddComponent<AudioListener>();
        
        // Remove existing main camera if there is one
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.gameObject != cameraObj)
        {
            Object.DestroyImmediate(mainCam.gameObject);
        }
        
        // Assign camera to PlayerController
        PlayerController pc = player.GetComponent<PlayerController>();
        SerializedObject so = new SerializedObject(pc);
        so.FindProperty("cameraTransform").objectReferenceValue = cameraHolder.transform;
        so.ApplyModifiedProperties();
        
        // Select the player
        Selection.activeGameObject = player;
        
        Debug.Log("[LevelSetup] Player created! Press Play to test movement.");
    }
    
    private static void CreateWall(string name, Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = position;
        wall.transform.localScale = scale;
    }
    
    private static void CreateObstacle(string name, Vector3 position, Vector3 scale)
    {
        GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.name = name;
        obstacle.transform.position = position;
        obstacle.transform.localScale = scale;
        
        // Give it a slightly different color for visibility
        Renderer renderer = obstacle.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.6f, 0.6f, 0.7f);
            renderer.material = mat;
        }
    }
    
    [MenuItem("Tools/THE PALE/Quick Play Test")]
    public static void QuickPlayTest()
    {
        // Setup if needed
        if (GameObject.Find("Ground") == null)
            SetupTestLevel();
        
        if (GameObject.Find("Player") == null)
            CreatePlayer();
        
        // Enter play mode
        EditorApplication.isPlaying = true;
    }
}
