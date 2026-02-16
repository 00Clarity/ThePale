using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(RegionBasedTerrain))]
public class RegionBasedTerrainEditor : Editor
{
    public override void OnInspectorGUI()
    {
        RegionBasedTerrain generator = (RegionBasedTerrain)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("Generate World", GUILayout.Height(35)))
        {
            generator.GenerateWorld();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = new Color(0.5f, 0.5f, 0.9f);
        if (GUILayout.Button("Random Seed", GUILayout.Height(35)))
        {
            generator.RandomizeSeed();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // Info box
        EditorGUILayout.HelpBox(
            "REGION LAYOUT:\n" +
            "• SOUTH: Pale Coast (flat, starter area)\n" +
            "• CENTER: Plains (settlements, roads)\n" +
            "• WEST: Fungal Reaches\n" +
            "• EAST: Crystal Wastes\n" +
            "• NORTH: Mountains (barrier)\n" +
            "• CENTER-NORTH: The Sanctum (God's domain)\n\n" +
            "World Size: 3.2km × 3.2km (~10 sq km)",
            MessageType.Info
        );
    }
}
