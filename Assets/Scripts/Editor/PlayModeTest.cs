using UnityEngine;
using UnityEditor;

/// <summary>
/// Quick play mode test - enters play mode and verifies combat system.
/// Run via Tools > THE PALE > Enter Play Mode Test
/// </summary>
public class PlayModeTest
{
    [MenuItem("Tools/THE PALE/Enter Play Mode Test")]
    public static void EnterPlayModeTest()
    {
        Debug.Log("========================================");
        Debug.Log("    PRE-PLAY VERIFICATION");
        Debug.Log("========================================");
        
        // Verify components
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("[Test] No PlayerController found!");
            return;
        }
        
        Debug.Log("[Test] ✓ PlayerController found");
        
        // Check for combat components
        HealthSystem health = player.GetComponent<HealthSystem>();
        CombatController combat = player.GetComponent<CombatController>();
        
        if (health == null)
        {
            health = player.gameObject.AddComponent<HealthSystem>();
            health.maxHealth = 100f;
            health.currentHealth = 100f;
            Debug.Log("[Test] Added HealthSystem to player");
        }
        else
        {
            Debug.Log("[Test] ✓ HealthSystem exists");
        }
        
        if (combat == null)
        {
            combat = player.gameObject.AddComponent<CombatController>();
            Debug.Log("[Test] Added CombatController to player");
        }
        else
        {
            Debug.Log("[Test] ✓ CombatController exists");
        }
        
        // Check for tester
        CombatTester tester = player.GetComponent<CombatTester>();
        if (tester == null)
        {
            tester = player.gameObject.AddComponent<CombatTester>();
            tester.runTestOnStart = true;
            Debug.Log("[Test] Added CombatTester");
        }
        
        // Save scene
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );
        
        Debug.Log("[Test] Entering Play Mode...");
        Debug.Log("========================================");
        
        // Enter play mode
        EditorApplication.isPlaying = true;
    }
    
    [MenuItem("Tools/THE PALE/Stop Play Mode")]
    public static void StopPlayMode()
    {
        EditorApplication.isPlaying = false;
        Debug.Log("[Test] Stopped play mode");
    }
}
