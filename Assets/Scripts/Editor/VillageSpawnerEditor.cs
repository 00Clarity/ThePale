using UnityEngine;
using UnityEditor;

namespace ThePale.Spawner.Editor
{
    /// <summary>
    /// Custom inspector for VillageSpawner with spawn/clear buttons.
    /// </summary>
    [CustomEditor(typeof(VillageSpawner))]
    public class VillageSpawnerEditor : UnityEditor.Editor
    {
        private VillageSpawner spawner;

        void OnEnable()
        {
            spawner = (VillageSpawner)target;
        }

        public override void OnInspectorGUI()
        {
            // Draw default inspector
            DrawDefaultInspector();

            EditorGUILayout.Space(10);

            // === STATUS ===
            EditorGUILayout.LabelField("Status", EditorStyles.boldLabel);
            
            if (spawner.template != null)
            {
                EditorGUILayout.LabelField($"Template: {spawner.template.templateName}");
                EditorGUILayout.LabelField($"Buildings to spawn: {spawner.template.TotalBuildings}");
                EditorGUILayout.LabelField($"NPCs to spawn: {spawner.template.TotalNPCs}");
            }
            else
            {
                EditorGUILayout.HelpBox("Assign a Village Template to spawn a village.", MessageType.Info);
            }

            if (spawner.HasSpawned)
            {
                EditorGUILayout.LabelField($"Spawned: {spawner.SpawnedBuildings.Count} buildings, {spawner.SpawnedNPCs.Count} NPCs");
            }

            EditorGUILayout.Space(10);

            // === SPAWN BUTTONS ===
            EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

            EditorGUI.BeginDisabledGroup(spawner.template == null);

            EditorGUILayout.BeginHorizontal();
            
            GUI.backgroundColor = spawner.HasSpawned ? Color.yellow : Color.green;
            if (GUILayout.Button(spawner.HasSpawned ? "Respawn Village" : "Spawn Village", GUILayout.Height(30)))
            {
                Undo.RegisterFullObjectHierarchyUndo(spawner.gameObject, "Spawn Village");
                spawner.SpawnVillage();
                EditorUtility.SetDirty(spawner);
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();

            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(!spawner.HasSpawned);
            
            GUI.backgroundColor = Color.red;
            if (GUILayout.Button("Clear Village"))
            {
                if (EditorUtility.DisplayDialog("Clear Village", 
                    "This will destroy all spawned buildings and NPCs. Continue?", 
                    "Clear", "Cancel"))
                {
                    Undo.RegisterFullObjectHierarchyUndo(spawner.gameObject, "Clear Village");
                    spawner.ClearVillage();
                    EditorUtility.SetDirty(spawner);
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUI.EndDisabledGroup();

            EditorGUILayout.Space(10);

            // === QUICK CREATE ===
            EditorGUILayout.LabelField("Quick Create", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New Building Def"))
            {
                CreateBuildingDefinition();
            }
            if (GUILayout.Button("New NPC Def"))
            {
                CreateNPCDefinition();
            }
            if (GUILayout.Button("New Template"))
            {
                CreateVillageTemplate();
            }
            EditorGUILayout.EndHorizontal();

            // === TIPS ===
            EditorGUILayout.Space(10);
            
            if (!spawner.HasSpawned && spawner.template != null)
            {
                EditorGUILayout.HelpBox(
                    "Position this GameObject where you want the village center.\n" +
                    "The green circle in Scene view shows the village area.",
                    MessageType.Info);
            }
        }

        private void CreateBuildingDefinition()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create Building Definition",
                "New Building",
                "asset",
                "Create a new building definition");

            if (!string.IsNullOrEmpty(path))
            {
                BuildingDefinition def = ScriptableObject.CreateInstance<BuildingDefinition>();
                AssetDatabase.CreateAsset(def, path);
                AssetDatabase.SaveAssets();
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = def;
            }
        }

        private void CreateNPCDefinition()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create NPC Definition",
                "New NPC",
                "asset",
                "Create a new NPC definition");

            if (!string.IsNullOrEmpty(path))
            {
                NPCDefinition def = ScriptableObject.CreateInstance<NPCDefinition>();
                AssetDatabase.CreateAsset(def, path);
                AssetDatabase.SaveAssets();
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = def;
            }
        }

        private void CreateVillageTemplate()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create Village Template",
                "New Village",
                "asset",
                "Create a new village template");

            if (!string.IsNullOrEmpty(path))
            {
                VillageTemplate template = ScriptableObject.CreateInstance<VillageTemplate>();
                AssetDatabase.CreateAsset(template, path);
                AssetDatabase.SaveAssets();
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = template;
            }
        }
    }
}
