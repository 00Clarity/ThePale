using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(WorldGenerator))]
public class WorldGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        WorldGenerator generator = (WorldGenerator)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        EditorGUILayout.LabelField("Generation Controls", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.5f, 0.8f, 0.5f);
        if (GUILayout.Button("Generate New World", GUILayout.Height(35)))
        {
            generator.GenerateWorld(-1);
            EditorUtility.SetDirty(generator);
        }
        
        GUI.backgroundColor = new Color(0.5f, 0.5f, 0.8f);
        if (GUILayout.Button("Regenerate Same", GUILayout.Height(35)))
        {
            generator.GenerateWorld(generator.CurrentSeed);
            EditorUtility.SetDirty(generator);
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // Status
        EditorGUILayout.LabelField("Status", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Current Seed: {generator.CurrentSeed}");
        EditorGUILayout.LabelField($"Generated: {generator.IsGenerated}");
        EditorGUILayout.LabelField($"Spawn Point: {generator.PlayerSpawnPoint}");
        EditorGUILayout.LabelField($"World: 3.2km × 3.2km (~10 sq km)");
    }
}
