using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ReimportTownModels
{
    [MenuItem("Tools/The Pale/Reimport Town FBX (prefabs + props)")]
    public static void ReimportTownFbx()
    {
        var folders = new[]
        {
            "Assets/Models/town-prefabs",
            "Assets/Models/town-props",
        };

        var guids = AssetDatabase.FindAssets("t:Model", folders);
        int reimported = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                    continue;

                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                    continue;

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                reimported++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.Refresh();
        Debug.Log($"[The Pale] Reimported {reimported} FBX files from town-prefabs/town-props.");
    }

    [MenuItem("Tools/The Pale/Reimport Town FBX (prefabs only)")]
    public static void ReimportTownPrefabFbxOnly()
    {
        var folders = new[] { "Assets/Models/town-prefabs" };
        var guids = AssetDatabase.FindAssets("t:Model", folders);
        int reimported = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                    continue;

                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                    continue;

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                reimported++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.Refresh();
        Debug.Log($"[The Pale] Reimported {reimported} FBX files from town-prefabs.");
    }
}

