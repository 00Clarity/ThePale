using UnityEngine;

/// <summary>
/// Creates a water plane for ocean and lakes.
/// </summary>
[ExecuteInEditMode]
public class WaterPlane : MonoBehaviour
{
    [Header("Water Settings")]
    [Tooltip("Height of the water surface")]
    public float waterLevel = 2f;
    
    [Tooltip("Size of the water plane (should cover world)")]
    public float planeSize = 4000f;
    
    [Header("Appearance")]
    public Color shallowColor = new Color(0.2f, 0.5f, 0.6f, 0.85f);
    public Color deepColor = new Color(0.05f, 0.15f, 0.25f, 0.95f);
    
    [Header("Simple Waves (shader-based later)")]
    public bool animateWaves = true;
    public float waveSpeed = 0.5f;
    public float waveScale = 0.3f;
    
    [Header("References")]
    public MeshRenderer waterRenderer;
    public MeshFilter waterMeshFilter;
    
    private Material waterMaterial;
    
    [ContextMenu("Create Water")]
    public void CreateWater()
    {
        // Create or get child object for water
        Transform waterChild = transform.Find("WaterSurface");
        GameObject waterObj;
        
        if (waterChild == null)
        {
            waterObj = new GameObject("WaterSurface");
            waterObj.transform.SetParent(transform);
        }
        else
        {
            waterObj = waterChild.gameObject;
        }
        
        // Position
        waterObj.transform.localPosition = new Vector3(planeSize / 2f, waterLevel, planeSize / 2f);
        waterObj.transform.localRotation = Quaternion.identity;
        waterObj.transform.localScale = Vector3.one;
        
        // Mesh Filter
        waterMeshFilter = waterObj.GetComponent<MeshFilter>();
        if (waterMeshFilter == null)
        {
            waterMeshFilter = waterObj.AddComponent<MeshFilter>();
        }
        
        // Create plane mesh
        waterMeshFilter.sharedMesh = CreatePlaneMesh();
        
        // Mesh Renderer
        waterRenderer = waterObj.GetComponent<MeshRenderer>();
        if (waterRenderer == null)
        {
            waterRenderer = waterObj.AddComponent<MeshRenderer>();
        }
        
        // Create material
        CreateWaterMaterial();
        waterRenderer.sharedMaterial = waterMaterial;
        
        // Disable shadows
        waterRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        waterRenderer.receiveShadows = false;
        
        Debug.Log($"[WaterPlane] Created water at height {waterLevel}");
    }
    
    Mesh CreatePlaneMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "WaterPlaneMesh";
        
        // Simple quad, scaled by planeSize
        float half = planeSize / 2f;
        
        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-half, 0, -half),
            new Vector3(-half, 0, half),
            new Vector3(half, 0, half),
            new Vector3(half, 0, -half)
        };
        
        int[] triangles = new int[] { 0, 1, 2, 0, 2, 3 };
        
        Vector2[] uvs = new Vector2[]
        {
            new Vector2(0, 0),
            new Vector2(0, 1),
            new Vector2(1, 1),
            new Vector2(1, 0)
        };
        
        Vector3[] normals = new Vector3[]
        {
            Vector3.up,
            Vector3.up,
            Vector3.up,
            Vector3.up
        };
        
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.normals = normals;
        
        return mesh;
    }
    
    void CreateWaterMaterial()
    {
        // Try to use URP/Standard transparent shader
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        
        waterMaterial = new Material(shader);
        waterMaterial.name = "WaterMaterial";
        
        // Set up for transparency
        waterMaterial.SetFloat("_Surface", 1); // Transparent (URP)
        waterMaterial.SetFloat("_Mode", 3); // Transparent (Standard)
        
        // Color
        waterMaterial.SetColor("_BaseColor", shallowColor);
        waterMaterial.SetColor("_Color", shallowColor);
        
        // Make it transparent
        waterMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        waterMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        waterMaterial.SetInt("_ZWrite", 0);
        waterMaterial.DisableKeyword("_ALPHATEST_ON");
        waterMaterial.EnableKeyword("_ALPHABLEND_ON");
        waterMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        waterMaterial.renderQueue = 3000;
        
        // Smoothness for some reflection
        waterMaterial.SetFloat("_Smoothness", 0.9f);
        waterMaterial.SetFloat("_Glossiness", 0.9f);
    }
    
    void Update()
    {
        // Simple wave animation (moves the plane slightly)
        if (animateWaves && Application.isPlaying && waterRenderer != null)
        {
            Transform t = waterRenderer.transform;
            float wave = Mathf.Sin(Time.time * waveSpeed) * waveScale;
            t.localPosition = new Vector3(t.localPosition.x, waterLevel + wave, t.localPosition.z);
        }
    }
    
    [ContextMenu("Update Water Level")]
    public void UpdateWaterLevel()
    {
        if (waterRenderer != null)
        {
            waterRenderer.transform.localPosition = new Vector3(
                planeSize / 2f, 
                waterLevel, 
                planeSize / 2f
            );
        }
    }
    
    [ContextMenu("Update Water Color")]
    public void UpdateWaterColor()
    {
        if (waterMaterial != null)
        {
            waterMaterial.SetColor("_BaseColor", shallowColor);
            waterMaterial.SetColor("_Color", shallowColor);
        }
    }
}
