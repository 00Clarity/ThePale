using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TerrainPainter))]
public class TerrainPainterEditor : Editor
{
    [MenuItem("ThePale/Paint Terrain")]
    static void PaintTerrainMenu()
    {
        var terrain = Object.FindFirstObjectByType<TerrainPainter>();
        if (terrain != null)
        {
            terrain.PaintTerrain();
            SceneView.RepaintAll();
            Debug.Log("[TerrainPainter] Painted terrain via menu");
        }
        else
        {
            Debug.LogWarning("[TerrainPainter] No TerrainPainter found in scene");
        }
    }
    
    public override void OnInspectorGUI()
    {
        TerrainPainter painter = (TerrainPainter)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.4f, 0.7f, 0.4f);
        if (GUILayout.Button("Paint Terrain", GUILayout.Height(35)))
        {
            painter.PaintTerrain();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = new Color(0.5f, 0.5f, 0.9f);
        if (GUILayout.Button("Randomize Biomes", GUILayout.Height(35)))
        {
            painter.RandomizeBiomes();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "Paints terrain based on:\n\n" +
            "• Height: Beach → Lowland → Midland → Highland → Peak\n" +
            "• Slope: Steep areas get rock\n" +
            "• Biome noise: Variation within zones\n\n" +
            "Colors are placeholder - replace with real textures later.",
            MessageType.Info
        );
    }
}
