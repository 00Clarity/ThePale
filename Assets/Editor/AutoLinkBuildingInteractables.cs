using UnityEditor;
using UnityEngine;
using ThePale.Spawner;

/// <summary>
/// Editor utility: auto-link BuildingDefinition.interactablesPrefab by naming convention.
/// Expects:
/// - building FBX: Assets/Models/town-prefabs/<name>.fbx
/// - props FBX:     Assets/Models/town-props/<name>_props.fbx
/// </summary>
public static class AutoLinkBuildingInteractables
{
    [MenuItem("Tools/The Pale/Village/Auto-link Building Interactables")]
    public static void AutoLink()
    {
        string[] definitionGuids = AssetDatabase.FindAssets("t:BuildingDefinition", new[] { "Assets/VillageData/Buildings" });
        int linked = 0;
        int missing = 0;

        foreach (string guid in definitionGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var def = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(path);
            if (def == null || def.prefab == null)
                continue;

            string prefabPath = AssetDatabase.GetAssetPath(def.prefab);
            string baseName = System.IO.Path.GetFileNameWithoutExtension(prefabPath);

            string propsPath = $"Assets/Models/town-props/{baseName}_props.fbx";
            var propsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(propsPath);

            if (propsPrefab == null)
            {
                missing++;
                continue;
            }

            def.interactablesPrefab = propsPrefab;
            def.spawnInteractables = true;
            EditorUtility.SetDirty(def);
            linked++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[AutoLinkBuildingInteractables] Linked {linked} definitions. Missing props for {missing}.");
    }
}

