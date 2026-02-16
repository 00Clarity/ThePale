using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PaleIslandGenerator))]
public class PaleIslandGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        PaleIslandGenerator gen = (PaleIslandGenerator)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
        if (GUILayout.Button("Generate Island", GUILayout.Height(40)))
        {
            gen.GenerateIsland();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = new Color(0.5f, 0.5f, 0.9f);
        if (GUILayout.Button("Randomize", GUILayout.Height(40)))
        {
            gen.Randomize();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "THE PALE - A dying island\n\n" +
            "• Island Shape: Coastline complexity & size\n" +
            "• Terrain: Roughness & flat land amount\n" +
            "• Mountains: Major peaks as landmarks\n" +
            "• Rivers: Flow from highlands to sea\n" +
            "• Lakes: Interior water bodies\n\n" +
            "Ocean surrounds the island.\n" +
            "3.2km × 3.2km (~10 sq km)",
            MessageType.Info
        );
    }
}
