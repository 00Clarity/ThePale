using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PaleTerrainGenerator))]
public class PaleTerrainGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        PaleTerrainGenerator gen = (PaleTerrainGenerator)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        EditorGUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
        if (GUILayout.Button("Generate Terrain", GUILayout.Height(40)))
        {
            gen.GenerateTerrain();
            EditorUtility.SetDirty(gen.terrain);
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = new Color(0.5f, 0.5f, 0.9f);
        if (GUILayout.Button("Random Seed", GUILayout.Height(40)))
        {
            gen.RandomizeSeed();
            EditorUtility.SetDirty(gen.terrain);
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "TERRAIN STRUCTURE:\n\n" +
            "SOUTH (ny=0): Coast - very flat, sea level\n" +
            "↓\n" +
            "LOWLANDS (ny=0.15-0.45): 60% of map, mostly flat, settlements\n" +
            "↓\n" +
            "MIDLANDS (ny=0.45-0.7): Rolling hills, forests\n" +
            "↓\n" +
            "THE SANCTUM: Central landmark mountain\n" +
            "↓\n" +
            "NORTH (ny=0.82+): Mountain barrier\n\n" +
            "Valleys carve natural paths through terrain.\n" +
            "3.2km × 3.2km (~10 sq km)",
            MessageType.Info
        );
        
        EditorGUILayout.Space(5);
        
        // Quick presets
        EditorGUILayout.LabelField("Quick Adjustments", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("More Flat"))
        {
            gen.southFlatness = Mathf.Min(0.95f, gen.southFlatness + 0.1f);
            gen.northFlatness = Mathf.Min(0.5f, gen.northFlatness + 0.1f);
            gen.GenerateTerrain();
        }
        if (GUILayout.Button("More Hills"))
        {
            gen.southFlatness = Mathf.Max(0.5f, gen.southFlatness - 0.1f);
            gen.northFlatness = Mathf.Max(0.05f, gen.northFlatness - 0.1f);
            gen.GenerateTerrain();
        }
        if (GUILayout.Button("More Valleys"))
        {
            gen.valleyCount = Mathf.Min(8, gen.valleyCount + 1);
            gen.valleyWidth = Mathf.Min(150f, gen.valleyWidth + 20f);
            gen.GenerateTerrain();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Taller Mountains"))
        {
            gen.maxHeight = Mathf.Min(250f, gen.maxHeight + 25f);
            gen.GenerateTerrain();
        }
        if (GUILayout.Button("Lower Mountains"))
        {
            gen.maxHeight = Mathf.Max(75f, gen.maxHeight - 25f);
            gen.GenerateTerrain();
        }
        if (GUILayout.Button("More Variety"))
        {
            gen.varietyStrength = Mathf.Min(0.6f, gen.varietyStrength + 0.1f);
            gen.GenerateTerrain();
        }
        EditorGUILayout.EndHorizontal();
    }
}
