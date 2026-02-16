using UnityEngine;
using UnityEditor;

namespace ThePale.Core.Editor
{
    /// <summary>
    /// Custom inspector for VillageManager with convenient debug buttons.
    /// </summary>
    [CustomEditor(typeof(VillageManager))]
    public class VillageManagerEditor : UnityEditor.Editor
    {
        private VillageManager manager;

        void OnEnable()
        {
            manager = (VillageManager)target;
        }

        public override void OnInspectorGUI()
        {
            // Draw default inspector
            DrawDefaultInspector();

            EditorGUILayout.Space(10);

            // === SETUP SECTION ===
            EditorGUILayout.LabelField("Setup", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Create TimeSystem"))
            {
                manager.CreateTimeSystem();
            }
            if (GUILayout.Button("Refresh Entities"))
            {
                manager.RefreshEntityLists();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            // === TIME CONTROLS ===
            EditorGUILayout.LabelField("Time Controls", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("⏸ Pause/Resume"))
            {
                manager.DebugTogglePause();
            }
            if (GUILayout.Button("→ Force Tick"))
            {
                manager.DebugForceTick();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 Hour"))
            {
                manager.DebugSkipHours(1);
            }
            if (GUILayout.Button("+6 Hours"))
            {
                manager.DebugSkipHours(6);
            }
            if (GUILayout.Button("+1 Day"))
            {
                manager.DebugSkipDays(1);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            // === DEBUG SECTION ===
            EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Restore All Needs"))
            {
                manager.DebugRestoreAllNeeds();
            }
            if (GUILayout.Button("Log All NPCs"))
            {
                manager.DebugLogAllNPCs();
            }
            EditorGUILayout.EndHorizontal();

            // === QUICK STATS ===
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(10);
                EditorGUILayout.LabelField("Quick Stats", EditorStyles.boldLabel);
                
                EditorGUILayout.LabelField($"Time: {(TimeSystem.Instance?.TimeString ?? "N/A")}");
                EditorGUILayout.LabelField($"NPCs: {manager.AliveNPCs} alive / {manager.TotalNPCs} total");
                
                // Force repaint during play mode
                Repaint();
            }
        }
    }
}
