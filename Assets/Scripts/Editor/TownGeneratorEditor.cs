using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(TownGenerator))]
public class TownGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        TownGenerator generator = (TownGenerator)target;
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Generate Town", GUILayout.Height(30)))
        {
            generator.GenerateTown();
        }
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear Town"))
        {
            generator.ClearTown();
        }
        if (GUILayout.Button("New Seed"))
        {
            generator.RegenerateNewSeed();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Auto-Setup", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Auto-Populate from Medieval Kit", GUILayout.Height(25)))
        {
            AutoPopulateMedievalKit(generator);
        }
        
        EditorGUILayout.HelpBox(
            "Click 'Auto-Populate' to automatically fill prefab arrays from Assets/Models/MedievalKit/", 
            MessageType.Info);
    }
    
    void AutoPopulateMedievalKit(TownGenerator generator)
    {
        string kitPath = "Assets/Models/MedievalKit";
        
        // Find all FBX files
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { kitPath });
        
        List<GameObject> walls = new List<GameObject>();
        List<GameObject> wallDoors = new List<GameObject>();
        List<GameObject> wallWindows = new List<GameObject>();
        List<GameObject> corners = new List<GameObject>();
        List<GameObject> floors = new List<GameObject>();
        List<GameObject> roofs = new List<GameObject>();
        List<GameObject> roofFronts = new List<GameObject>();
        List<GameObject> props = new List<GameObject>();
        List<GameObject> chimneys = new List<GameObject>();
        List<GameObject> balconies = new List<GameObject>();
        List<GameObject> fences = new List<GameObject>();
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            
            string name = prefab.name.ToLower();
            
            // Categorize by name
            if (name.Contains("wall"))
            {
                if (name.Contains("door"))
                    wallDoors.Add(prefab);
                else if (name.Contains("window"))
                    wallWindows.Add(prefab);
                else
                    walls.Add(prefab);
            }
            else if (name.Contains("corner"))
            {
                corners.Add(prefab);
            }
            else if (name.Contains("floor"))
            {
                floors.Add(prefab);
            }
            else if (name.Contains("roof"))
            {
                if (name.Contains("front"))
                    roofFronts.Add(prefab);
                else
                    roofs.Add(prefab);
            }
            else if (name.Contains("chimney"))
            {
                chimneys.Add(prefab);
            }
            else if (name.Contains("balcony"))
            {
                balconies.Add(prefab);
            }
            else if (name.Contains("fence"))
            {
                fences.Add(prefab);
            }
            else if (name.Contains("prop") || name.Contains("crate") || name.Contains("wagon") || name.Contains("brick"))
            {
                props.Add(prefab);
            }
        }
        
        // Apply to generator
        Undo.RecordObject(generator, "Auto-Populate Medieval Kit");
        
        generator.wallPrefabs = walls.ToArray();
        generator.wallDoorPrefabs = wallDoors.ToArray();
        generator.wallWindowPrefabs = wallWindows.ToArray();
        generator.cornerPrefabs = corners.ToArray();
        generator.floorPrefabs = floors.ToArray();
        generator.roofPrefabs = roofs.ToArray();
        generator.roofFrontPrefabs = roofFronts.ToArray();
        generator.propPrefabs = props.ToArray();
        generator.chimneyPrefabs = chimneys.ToArray();
        generator.balconyPrefabs = balconies.ToArray();
        generator.fencePrefabs = fences.ToArray();
        
        EditorUtility.SetDirty(generator);
        
        Debug.Log($"[TownGenerator] Auto-populated prefabs:\n" +
            $"  Walls: {walls.Count}\n" +
            $"  Door Walls: {wallDoors.Count}\n" +
            $"  Window Walls: {wallWindows.Count}\n" +
            $"  Corners: {corners.Count}\n" +
            $"  Floors: {floors.Count}\n" +
            $"  Roofs: {roofs.Count}\n" +
            $"  Roof Fronts: {roofFronts.Count}\n" +
            $"  Props: {props.Count}\n" +
            $"  Chimneys: {chimneys.Count}\n" +
            $"  Balconies: {balconies.Count}\n" +
            $"  Fences: {fences.Count}");
    }
}
