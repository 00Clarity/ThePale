using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(SimpleTownGenerator))]
public class SimpleTownGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        SimpleTownGenerator generator = (SimpleTownGenerator)target;
        
        EditorGUILayout.Space(15);
        EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);
        
        // Big generate button
        GUI.backgroundColor = Color.green;
        if (GUILayout.Button("Generate Town", GUILayout.Height(35)))
        {
            generator.GenerateTown();
        }
        GUI.backgroundColor = Color.white;
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Clear Town", GUILayout.Height(25)))
        {
            generator.ClearTown();
        }
        
        if (GUILayout.Button("New Seed", GUILayout.Height(25)))
        {
            generator.RegenerateNewSeed();
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Position", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Move to Player", GUILayout.Height(25)))
        {
            generator.MoveToPlayer();
        }
        
        if (GUILayout.Button("Move to Camera", GUILayout.Height(25)))
        {
            generator.MoveToCamera();
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // Info
        EditorGUILayout.HelpBox(
            "1. Move generator to desired location (or use buttons above)\n" +
            "2. Click 'Generate Town'\n" +
            "3. If buildings are sideways, adjust 'Building Rotation Offset' (try -90 or 90)", 
            MessageType.Info);
    }
}
