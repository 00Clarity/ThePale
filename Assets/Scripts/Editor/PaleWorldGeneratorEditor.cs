using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PaleWorldGenerator))]
public class PaleWorldGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        PaleWorldGenerator gen = (PaleWorldGenerator)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
        if (GUILayout.Button("Generate", GUILayout.Height(40)))
        {
            gen.GenerateWorld();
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
            "Simple controls:\n\n" +
            "• Roughness: 0 = flat, 1 = mountainous\n" +
            "• Flat Area %: How much is buildable\n" +
            "• Major Peaks: Landmark mountains\n" +
            "• Valleys: Natural paths\n\n" +
            "3.2km × 3.2km (~10 sq km)",
            MessageType.Info
        );
    }
}
