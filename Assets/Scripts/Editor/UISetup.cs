using UnityEngine;
using UnityEditor;
using UnityEngine.UI;


/// <summary>
/// Editor utilities for setting up UI elements.
/// </summary>
public class UISetup
{
    [MenuItem("Tools/THE PALE/Setup Stamina UI")]
    public static void SetupStaminaUI()
    {
        // Delete any existing stamina bar
        StaminaBarVisual existingBar = Object.FindFirstObjectByType<StaminaBarVisual>();
        if (existingBar != null)
        {
            Object.DestroyImmediate(existingBar.gameObject);
        }
        
        // Find or create Canvas
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
        }
        
        // Create stamina bar container
        GameObject staminaBarGO = new GameObject("StaminaBar");
        staminaBarGO.transform.SetParent(canvas.transform, false);
        
        RectTransform barRect = staminaBarGO.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);  // Bottom-left
        barRect.anchorMax = new Vector2(0f, 0f);
        barRect.pivot = new Vector2(0f, 0f);
        barRect.anchoredPosition = new Vector2(20, 20);
        barRect.sizeDelta = new Vector2(120, 12);
        
        // Create background (black bar)
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(staminaBarGO.transform, false);
        
        RectTransform bgRect = bgGO.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;
        
        Image bgImage = bgGO.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        
        // Create fill (green bar) - THIS IS THE KEY PART
        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(staminaBarGO.transform, false);
        
        RectTransform fillRect = fillGO.AddComponent<RectTransform>();
        // Stretch to fill parent with small padding
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2, 2);  // Left, Bottom padding
        fillRect.offsetMax = new Vector2(-2, -2); // Right, Top padding (negative)
        
        Image fillImage = fillGO.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.8f, 0.2f, 1f);
        // IMPORTANT: Set as Filled type for proper fill behavior
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = 0; // Left - fills from left, empties from right
        fillImage.fillAmount = 1f;
        
        // Add StaminaBarVisual to the Fill object (not the parent)
        fillGO.AddComponent<StaminaBarVisual>();
        
        Debug.Log("[UISetup] Added StaminaBarVisual to Fill object");
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );
        
        Selection.activeGameObject = staminaBarGO;
        Debug.Log("[UISetup] Stamina bar created! Horizontal bar, drains from right to left.");
    }
    
    [MenuItem("Tools/THE PALE/Setup Health UI")]
    public static void SetupHealthUI()
    {
        // Find or create Canvas
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[UISetup] No Canvas found! Run Setup Stamina UI first.");
            return;
        }
        
        // Delete existing health bar
        HealthBarVisual existingBar = Object.FindFirstObjectByType<HealthBarVisual>();
        if (existingBar != null)
        {
            Object.DestroyImmediate(existingBar.transform.parent.gameObject);
        }
        
        // Create health bar container (above stamina bar)
        GameObject healthBarGO = new GameObject("HealthBar");
        healthBarGO.transform.SetParent(canvas.transform, false);
        
        RectTransform barRect = healthBarGO.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);  // Bottom-left
        barRect.anchorMax = new Vector2(0f, 0f);
        barRect.pivot = new Vector2(0f, 0f);
        barRect.anchoredPosition = new Vector2(20, 40);  // Above stamina bar
        barRect.sizeDelta = new Vector2(150, 16);  // Larger than stamina
        
        // Create background
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(healthBarGO.transform, false);
        
        RectTransform bgRect = bgGO.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        bgRect.anchoredPosition = Vector2.zero;
        
        Image bgImage = bgGO.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        
        // Create fill (red bar)
        GameObject fillGO = new GameObject("Fill");
        fillGO.transform.SetParent(healthBarGO.transform, false);
        
        RectTransform fillRect = fillGO.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2, 2);
        fillRect.offsetMax = new Vector2(-2, -2);
        // Set pivot to left for proper left-to-right scaling
        fillRect.pivot = new Vector2(0f, 0.5f);
        
        Image fillImage = fillGO.AddComponent<Image>();
        fillImage.color = new Color(0.8f, 0.2f, 0.2f, 1f);  // Red
        
        // Add HealthBarVisual
        fillGO.AddComponent<HealthBarVisual>();
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );
        
        Selection.activeGameObject = healthBarGO;
        Debug.Log("[UISetup] Health bar created above stamina bar.");
    }
    
    [MenuItem("Tools/THE PALE/Setup Combat System")]
    public static void SetupCombatSystem()
    {
        // Find player
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("[UISetup] No PlayerController found!");
            return;
        }
        
        // Add HealthSystem if missing
        HealthSystem health = player.GetComponent<HealthSystem>();
        if (health == null)
        {
            health = player.gameObject.AddComponent<HealthSystem>();
            Debug.Log("[UISetup] Added HealthSystem to player");
        }
        
        // Add CombatController if missing
        CombatController combat = player.GetComponent<CombatController>();
        if (combat == null)
        {
            combat = player.gameObject.AddComponent<CombatController>();
            Debug.Log("[UISetup] Added CombatController to player");
        }
        
        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );
        
        Debug.Log("[UISetup] Combat system ready! Player has HealthSystem + CombatController.");
    }
}
