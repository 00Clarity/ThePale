using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Auto-runs combat setup on domain reload if not already configured.
/// </summary>
[InitializeOnLoad]
public class AutoSetupCombat
{
    static AutoSetupCombat()
    {
        // Delay to let Unity finish loading
        EditorApplication.delayCall += RunSetup;
    }
    
    static void RunSetup()
    {
        Debug.Log("[AutoSetup] Checking combat system...");
        
        // Find player
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.Log("[AutoSetup] No PlayerController found, skipping");
            return;
        }
        
        bool madeChanges = false;
        
        // Add HealthSystem if missing
        HealthSystem health = player.GetComponent<HealthSystem>();
        if (health == null)
        {
            health = player.gameObject.AddComponent<HealthSystem>();
            health.maxHealth = 100f;
            health.currentHealth = 100f;
            health.canRegenerate = true;
            health.regenRate = 5f;
            health.regenDelay = 3f;
            Debug.Log("[AutoSetup] ✓ Added HealthSystem to player");
            madeChanges = true;
        }
        else
        {
            Debug.Log("[AutoSetup] HealthSystem already exists");
        }
        
        // Add CombatController if missing
        CombatController combat = player.GetComponent<CombatController>();
        if (combat == null)
        {
            combat = player.gameObject.AddComponent<CombatController>();
            Debug.Log("[AutoSetup] ✓ Added CombatController to player");
            madeChanges = true;
        }
        else
        {
            Debug.Log("[AutoSetup] CombatController already exists");
        }
        
        // Add Inventory if missing
        Inventory inventory = player.GetComponent<Inventory>();
        if (inventory == null)
        {
            inventory = player.gameObject.AddComponent<Inventory>();
            inventory.maxSlots = 20;
            Debug.Log("[AutoSetup] ✓ Added Inventory to player");
            madeChanges = true;
        }
        
        // Add EquipmentManager if missing
        EquipmentManager equipment = player.GetComponent<EquipmentManager>();
        if (equipment == null)
        {
            equipment = player.gameObject.AddComponent<EquipmentManager>();
            Debug.Log("[AutoSetup] ✓ Added EquipmentManager to player");
            madeChanges = true;
        }
        
        // Create test enemy if none exists
        GameObject existingEnemy = GameObject.Find("TestEnemy");
        if (existingEnemy == null)
        {
            CreateTestEnemy(player.transform.position);
            madeChanges = true;
        }
        else
        {
            Debug.Log("[AutoSetup] TestEnemy already exists");
            
            // Add AI if missing
            if (existingEnemy.GetComponent<EnemyAI>() == null)
            {
                EnemyAI ai = existingEnemy.AddComponent<EnemyAI>();
                ai.detectionRange = 12f;
                ai.attackRange = 2.5f;
                ai.walkSpeed = 2f;
                ai.chaseSpeed = 4f;
                ai.attackDamage = 15f;
                Debug.Log("[AutoSetup] ✓ Added EnemyAI to existing TestEnemy");
                madeChanges = true;
            }
        }
        
        // Set up health UI if Canvas exists
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            HealthBarVisual healthBar = Object.FindFirstObjectByType<HealthBarVisual>();
            if (healthBar == null)
            {
                CreateHealthBar(canvas);
                madeChanges = true;
            }
            
            // InventoryUI creates itself when needed - no auto-setup required
        }
        
        // Add CombatTester for verification
        CombatTester tester = player.GetComponent<CombatTester>();
        if (tester == null)
        {
            tester = player.gameObject.AddComponent<CombatTester>();
            tester.runTestOnStart = true;
            Debug.Log("[AutoSetup] ✓ Added CombatTester for verification");
            madeChanges = true;
        }
        
        // Ensure autoTestSprint is disabled (may have been left on from testing)
        var playerField = typeof(PlayerController).GetField("autoTestSprint", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (playerField != null)
        {
            bool wasEnabled = (bool)playerField.GetValue(player);
            if (wasEnabled)
            {
                playerField.SetValue(player, false);
                Debug.Log("[AutoSetup] ✓ Disabled autoTestSprint (was left on from testing)");
                madeChanges = true;
            }
        }
        
        if (madeChanges)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[AutoSetup] ✓ Combat system configured! Save the scene.");
        }
        else
        {
            Debug.Log("[AutoSetup] Combat system already configured.");
        }
    }
    
    static void CreateTestEnemy(Vector3 playerPos)
    {
        // Create enemy 8 units in front of player spawn
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = "TestEnemy";
        enemy.transform.position = playerPos + new Vector3(0, 1, 8);  // y=1 so capsule sits on ground
        enemy.transform.localScale = new Vector3(1, 1, 1);
        
        // Red material
        Renderer renderer = enemy.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.8f, 0.2f, 0.2f);
        renderer.material = mat;
        
        // Add health system
        HealthSystem enemyHealth = enemy.AddComponent<HealthSystem>();
        enemyHealth.maxHealth = 50f;
        enemyHealth.currentHealth = 50f;
        enemyHealth.canRegenerate = false;
        
        // Add AI
        EnemyAI ai = enemy.AddComponent<EnemyAI>();
        ai.detectionRange = 12f;
        ai.attackRange = 2.5f;
        ai.walkSpeed = 2f;
        ai.chaseSpeed = 4f;
        ai.attackDamage = 15f;
        
        Debug.Log("[AutoSetup] ✓ Created TestEnemy with AI at " + enemy.transform.position);
    }
    
    static void CreateHealthBar(Canvas canvas)
    {
        // Create health bar container (above stamina bar)
        GameObject healthBarGO = new GameObject("HealthBar");
        healthBarGO.transform.SetParent(canvas.transform, false);
        
        RectTransform barRect = healthBarGO.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(0f, 0f);
        barRect.pivot = new Vector2(0f, 0f);
        barRect.anchoredPosition = new Vector2(20, 40);
        barRect.sizeDelta = new Vector2(150, 16);
        
        // Background
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(healthBarGO.transform, false);
        
        RectTransform bgRect = bgGO.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;
        
        UnityEngine.UI.Image bgImage = bgGO.AddComponent<UnityEngine.UI.Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        
        // Fill
        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(healthBarGO.transform, false);
        
        RectTransform fillRect = fillGO.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2, 2);
        fillRect.offsetMax = new Vector2(-2, -2);
        fillRect.pivot = new Vector2(0f, 0.5f);
        
        UnityEngine.UI.Image fillImage = fillGO.AddComponent<UnityEngine.UI.Image>();
        fillImage.color = new Color(0.8f, 0.2f, 0.2f, 1f);
        
        fillGO.AddComponent<HealthBarVisual>();
        
        Debug.Log("[AutoSetup] ✓ Created HealthBar UI");
    }
}
