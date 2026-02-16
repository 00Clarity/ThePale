using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Generates river meshes with flow animation.
/// Works with PaleIslandGenerator's river paths.
/// </summary>
public class RiverGenerator : MonoBehaviour
{
    [Header("References")]
    public PaleIslandGenerator islandGenerator;
    public Terrain terrain;
    
    [Header("River Settings")]
    [Tooltip("Base width of rivers")]
    public float riverWidth = 25f;
    
    [Tooltip("Rivers widen toward the mouth")]
    public float widthGrowth = 1.5f;
    
    [Tooltip("Height above terrain")]
    public float waterOffset = 0.3f;
    
    [Header("Flow Animation")]
    public float flowSpeed = 0.5f;
    public float flowTiling = 0.1f;
    
    [Header("Appearance")]
    public Color riverColor = new Color(0.15f, 0.4f, 0.5f, 0.9f);
    public Color foamColor = new Color(0.6f, 0.7f, 0.75f, 0.5f);
    
    [Header("Quality")]
    [Tooltip("Points per river segment")]
    public int subdivisions = 5;
    
    // Generated
    private List<GameObject> riverObjects = new List<GameObject>();
    private Material riverMaterial;
    
    [ContextMenu("Generate Rivers")]
    public void GenerateRivers()
    {
        // Find references
        if (islandGenerator == null)
            islandGenerator = FindFirstObjectByType<PaleIslandGenerator>();
        if (terrain == null)
            terrain = FindFirstObjectByType<Terrain>();
            
        if (islandGenerator == null)
        {
            Debug.LogError("[RiverGen] No PaleIslandGenerator found!");
            return;
        }
        
        // Clear old rivers
        ClearRivers();
        
        // Create material
        CreateRiverMaterial();
        
        // Access river data via reflection (rivers is private)
        var riversField = typeof(PaleIslandGenerator).GetField("rivers", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        if (riversField == null)
        {
            Debug.LogError("[RiverGen] Could not access river data. Generate island first!");
            return;
        }
        
        var rivers = riversField.GetValue(islandGenerator) as List<List<Vector2>>;
        
        if (rivers == null || rivers.Count == 0)
        {
            Debug.LogError("[RiverGen] No river data. Generate island first!");
            return;
        }
        
        Debug.Log($"[RiverGen] Generating {rivers.Count} rivers...");
        
        // Generate each river
        for (int i = 0; i < rivers.Count; i++)
        {
            GenerateRiverMesh(rivers[i], i);
        }
        
        Debug.Log($"[RiverGen] Created {riverObjects.Count} river meshes");
    }
    
    void GenerateRiverMesh(List<Vector2> path, int index)
    {
        if (path.Count < 2) return;
        
        // Create game object
        GameObject riverObj = new GameObject($"River_{index}");
        riverObj.transform.SetParent(transform);
        riverObj.transform.localPosition = Vector3.zero;
        
        MeshFilter mf = riverObj.AddComponent<MeshFilter>();
        MeshRenderer mr = riverObj.AddComponent<MeshRenderer>();
        
        mr.sharedMaterial = riverMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        
        // Build mesh
        Mesh mesh = new Mesh();
        mesh.name = $"RiverMesh_{index}";
        
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();
        
        float totalLength = 0;
        List<float> segmentLengths = new List<float>();
        
        // Calculate total length for UVs
        for (int i = 0; i < path.Count - 1; i++)
        {
            float len = Vector2.Distance(path[i], path[i + 1]) * 3200f;
            segmentLengths.Add(len);
            totalLength += len;
        }
        
        float currentLength = 0;
        
        for (int i = 0; i < path.Count; i++)
        {
            // Progress along river (0 = source, 1 = mouth)
            float t = i / (float)(path.Count - 1);
            
            // Width increases toward mouth
            float width = riverWidth * (1f + t * (widthGrowth - 1f));
            
            // World position
            float worldX = path[i].x * 3200f;
            float worldZ = path[i].y * 3200f;
            
            // Sample terrain height
            float terrainY = 0;
            if (terrain != null)
            {
                terrainY = terrain.SampleHeight(new Vector3(worldX, 0, worldZ));
            }
            float y = terrainY + waterOffset;
            
            // Direction for perpendicular
            Vector2 dir;
            if (i == 0)
                dir = (path[1] - path[0]).normalized;
            else if (i == path.Count - 1)
                dir = (path[i] - path[i - 1]).normalized;
            else
                dir = ((path[i + 1] - path[i - 1]) * 0.5f).normalized;
            
            Vector2 perp = new Vector2(-dir.y, dir.x);
            
            // Create vertices across width
            Vector3 left = new Vector3(
                worldX + perp.x * width * 0.5f,
                y,
                worldZ + perp.y * width * 0.5f
            );
            Vector3 right = new Vector3(
                worldX - perp.x * width * 0.5f,
                y,
                worldZ - perp.y * width * 0.5f
            );
            
            vertices.Add(left);
            vertices.Add(right);
            
            // UVs - V is along river for flow, U is across
            float v = currentLength * flowTiling;
            uvs.Add(new Vector2(0, v));
            uvs.Add(new Vector2(1, v));
            
            if (i < path.Count - 1)
            {
                currentLength += segmentLengths[i];
            }
            
            // Triangles
            if (i < path.Count - 1)
            {
                int baseIdx = i * 2;
                // Quad as two triangles
                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx + 1);
                
                triangles.Add(baseIdx + 1);
                triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx + 3);
            }
        }
        
        mesh.vertices = vertices.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        mf.sharedMesh = mesh;
        riverObjects.Add(riverObj);
    }
    
    void CreateRiverMaterial()
    {
        // Try to find/create a flow shader, fall back to standard
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        
        riverMaterial = new Material(shader);
        riverMaterial.name = "RiverMaterial";
        
        // Transparency
        riverMaterial.SetFloat("_Surface", 1);
        riverMaterial.SetFloat("_Mode", 3);
        riverMaterial.SetColor("_BaseColor", riverColor);
        riverMaterial.SetColor("_Color", riverColor);
        
        riverMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        riverMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        riverMaterial.SetInt("_ZWrite", 0);
        riverMaterial.EnableKeyword("_ALPHABLEND_ON");
        riverMaterial.renderQueue = 3001; // Just above water plane
        
        riverMaterial.SetFloat("_Smoothness", 0.95f);
        riverMaterial.SetFloat("_Glossiness", 0.95f);
    }
    
    [ContextMenu("Clear Rivers")]
    public void ClearRivers()
    {
        foreach (var obj in riverObjects)
        {
            if (obj != null)
            {
                if (Application.isPlaying)
                    Destroy(obj);
                else
                    DestroyImmediate(obj);
            }
        }
        riverObjects.Clear();
        
        // Also clear any children named River_*
        List<Transform> toDestroy = new List<Transform>();
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("River_"))
                toDestroy.Add(child);
        }
        foreach (var t in toDestroy)
        {
            if (Application.isPlaying)
                Destroy(t.gameObject);
            else
                DestroyImmediate(t.gameObject);
        }
    }
    
    // Simple flow animation (updates UV offset)
    void Update()
    {
        if (Application.isPlaying && riverMaterial != null)
        {
            float offset = Time.time * flowSpeed;
            riverMaterial.SetTextureOffset("_BaseMap", new Vector2(0, -offset));
            riverMaterial.SetTextureOffset("_MainTex", new Vector2(0, -offset));
        }
    }
}
