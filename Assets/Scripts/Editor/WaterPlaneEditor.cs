using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(WaterPlane))]
public class WaterPlaneEditor : Editor
{
    public override void OnInspectorGUI()
    {
        WaterPlane water = (WaterPlane)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space(15);
        
        GUI.backgroundColor = new Color(0.3f, 0.6f, 0.9f);
        if (GUILayout.Button("Create / Update Water", GUILayout.Height(35)))
        {
            water.CreateWater();
            SceneView.RepaintAll();
        }
        
        GUI.backgroundColor = Color.white;
        
        EditorGUILayout.Space(5);
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Raise Water"))
        {
            water.waterLevel += 0.5f;
            water.UpdateWaterLevel();
            SceneView.RepaintAll();
        }
        if (GUILayout.Button("Lower Water"))
        {
            water.waterLevel -= 0.5f;
            water.UpdateWaterLevel();
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "Creates a water plane for ocean and lakes.\n\n" +
            "Adjust 'Water Level' to match your terrain's sea level.\n" +
            "The terrain's beach height is ~0.04 of max height.",
            MessageType.Info
        );
    }
}
