using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(RiverGenerator))]
public class RiverGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        RiverGenerator gen = (RiverGenerator)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.3f, 0.6f, 0.9f);
        if (GUILayout.Button("Generate Rivers", GUILayout.Height(35)))
        {
            gen.GenerateRivers();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = new Color(0.9f, 0.5f, 0.5f);
        if (GUILayout.Button("Clear Rivers", GUILayout.Height(35)))
        {
            gen.ClearRivers();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "Generates river meshes from island generator paths.\n\n" +
            "1. Generate Island first (PaleIslandGenerator)\n" +
            "2. Then Generate Rivers\n\n" +
            "Rivers follow terrain height and widen toward the coast.\n" +
            "Flow animation plays in Play mode.",
            MessageType.Info
        );
    }
}
