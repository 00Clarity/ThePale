using UnityEngine;
using System.Collections;

/// <summary>
/// Automated combat system tester.
/// Attach to Player or any GameObject to run combat tests on play.
/// </summary>
public class CombatTester : MonoBehaviour
{
    [Header("Test Settings")]
    public bool runTestOnStart = true;
    public float testDelay = 1f;
    
    private PlayerController playerController;
    private CombatController combatController;
    private HealthSystem playerHealth;
    
    void Start()
    {
        playerController = GetComponent<PlayerController>();
        combatController = GetComponent<CombatController>();
        playerHealth = GetComponent<HealthSystem>();
        
        if (runTestOnStart)
        {
            StartCoroutine(RunCombatTests());
        }
    }
    
    IEnumerator RunCombatTests()
    {
        yield return new WaitForSeconds(testDelay);
        
        Debug.Log("========================================");
        Debug.Log("       COMBAT SYSTEM TEST START        ");
        Debug.Log("========================================");
        
        // Test 1: Verify components
        Debug.Log("\n[TEST 1] Component Check:");
        bool hasPlayer = playerController != null;
        bool hasCombat = combatController != null;
        bool hasHealth = playerHealth != null;
        
        Debug.Log($"  PlayerController: {(hasPlayer ? "✓" : "✗")}");
        Debug.Log($"  CombatController: {(hasCombat ? "✓" : "✗")}");
        Debug.Log($"  HealthSystem: {(hasHealth ? "✓" : "✗")}");
        
        if (!hasCombat)
        {
            Debug.LogError("[TEST] CombatController missing! Aborting tests.");
            yield break;
        }
        
        // Test 2: Initial state
        Debug.Log("\n[TEST 2] Initial State:");
        Debug.Log($"  Stamina: {playerController?.stamina ?? 0:F0}/{playerController?.MaxStamina ?? 0}");
        Debug.Log($"  Health: {playerHealth?.currentHealth ?? 0:F0}/{playerHealth?.maxHealth ?? 0}");
        Debug.Log($"  Can Attack: {combatController.canAttack}");
        Debug.Log($"  Is Blocking: {combatController.isBlocking}");
        
        // Test 3: Find enemy
        Debug.Log("\n[TEST 3] Enemy Detection:");
        HealthSystem enemy = FindEnemyInRange();
        if (enemy != null)
        {
            Debug.Log($"  Found enemy: {enemy.gameObject.name}");
            Debug.Log($"  Enemy health: {enemy.currentHealth:F0}/{enemy.maxHealth}");
        }
        else
        {
            Debug.Log("  No enemy in range");
        }
        
        // Test 4: Attack (simulate left click)
        Debug.Log("\n[TEST 4] Attack Test:");
        float staminaBefore = playerController?.stamina ?? 100;
        float enemyHealthBefore = enemy?.currentHealth ?? 0;
        
        // Face the enemy
        if (enemy != null)
        {
            transform.LookAt(new Vector3(enemy.transform.position.x, transform.position.y, enemy.transform.position.z));
            yield return new WaitForSeconds(0.2f);
        }
        
        // Simulate attack by directly calling the method via reflection or just check state
        Debug.Log($"  Stamina before attack: {staminaBefore:F0}");
        Debug.Log($"  Attack ready: {combatController.canAttack}");
        
        // We can't easily simulate mouse click, but we can verify the system is ready
        Debug.Log("  [Press Left Mouse Button to attack in-game]");
        
        // Test 5: Health regen test
        Debug.Log("\n[TEST 5] Health System Check:");
        if (playerHealth != null)
        {
            float originalHealth = playerHealth.currentHealth;
            playerHealth.TakeDamage(20f);
            Debug.Log($"  Damaged player: {originalHealth:F0} -> {playerHealth.currentHealth:F0}");
            Debug.Log($"  Can regenerate: {playerHealth.canRegenerate}");
            Debug.Log($"  Regen will start in {playerHealth.regenDelay}s");
        }
        
        // Test 6: Block test
        Debug.Log("\n[TEST 6] Block System:");
        Debug.Log($"  Block damage reduction: {combatController.blockDamageReduction * 100:F0}%");
        Debug.Log("  [Hold Right Mouse Button to block in-game]");
        
        Debug.Log("\n========================================");
        Debug.Log("       COMBAT SYSTEM TEST COMPLETE     ");
        Debug.Log("========================================");
        Debug.Log("\nManual tests:");
        Debug.Log("  - Left click near enemy to attack");
        Debug.Log("  - Right click to block");
        Debug.Log("  - Watch health bar regenerate after 3s");
        Debug.Log("  - Sprint to drain stamina, affects attacks");
    }
    
    HealthSystem FindEnemyInRange()
    {
        HealthSystem[] allHealth = FindObjectsByType<HealthSystem>(FindObjectsSortMode.None);
        foreach (var h in allHealth)
        {
            if (h.gameObject != gameObject) // Not self
            {
                float dist = Vector3.Distance(transform.position, h.transform.position);
                if (dist < 10f)
                {
                    return h;
                }
            }
        }
        return null;
    }
}
