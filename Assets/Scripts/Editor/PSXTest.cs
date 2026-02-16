using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor script to test PS1 shader setup
/// </summary>
public static class PSXTest
{
    [MenuItem("Tools/THE PALE/Create Test Cube")]
    public static void CreateTestCube()
    {
        // Create cube
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "PSX_TestCube";
        cube.transform.position = new Vector3(0, 0.5f, 3);
        
        // Use Standard shader directly for now
        Shader stdShader = Shader.Find("Standard");
        if (stdShader != null)
        {
            Material newMat = new Material(stdShader);
            newMat.color = new Color(0.5f, 0.5f, 0.5f);
            cube.GetComponent<Renderer>().material = newMat;
            Debug.Log("[PSXTest] Created test cube with Standard shader!");
        }
        else
        {
            Debug.LogWarning("[PSXTest] Could not find Standard shader!");
        }
        
        // Select it
        Selection.activeGameObject = cube;
        
        // Focus scene view on it
        SceneView.lastActiveSceneView?.FrameSelected();
    }
    
    [MenuItem("Tools/THE PALE/Create Test Scene")]
    public static void CreateTestScene()
    {
        // Create ground plane
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(2, 1, 2);
        
        // Create some test cubes with Standard shader
        Shader stdShader = Shader.Find("Standard");
        
        for (int i = 0; i < 5; i++)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = $"TestCube_{i}";
            cube.transform.position = new Vector3(
                Random.Range(-5f, 5f),
                0.5f,
                Random.Range(-5f, 5f)
            );
            cube.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            
            if (stdShader != null)
            {
                Material mat = new Material(stdShader);
                mat.color = new Color(Random.value, Random.value, Random.value);
                cube.GetComponent<Renderer>().material = mat;
            }
        }
        
        Debug.Log("[PSXTest] Created test scene with ground and cubes!");
    }
}
