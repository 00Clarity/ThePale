using UnityEngine;
using UnityEditor;

public class FixTerrainMaterial
{
    [MenuItem("Tools/Fix Terrain Material (Rough)")]
    public static void FixTerrain()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("No active terrain found!");
            return;
        }
        
        TerrainData data = terrain.terrainData;
        if (data == null)
        {
            Debug.LogError("No terrain data!");
            return;
        }
        
        // Get terrain layers
        TerrainLayer[] layers = data.terrainLayers;
        if (layers == null || layers.Length == 0)
        {
            Debug.Log("No terrain layers found");
            return;
        }
        
        foreach (TerrainLayer layer in layers)
        {
            if (layer != null)
            {
                // Make it rough (low smoothness = matte finish)
                layer.smoothness = 0.1f;
                layer.metallic = 0f;
                
                Debug.Log($"Fixed layer: {layer.name} - smoothness=0.1, metallic=0");
                EditorUtility.SetDirty(layer);
            }
        }
        
        AssetDatabase.SaveAssets();
        Debug.Log("Terrain layers fixed - should look matte now");
    }
}
