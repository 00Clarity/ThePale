using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual health bar using localScale (same pattern as stamina).
/// Listens to HealthSystem events.
/// </summary>
public class HealthBarVisual : MonoBehaviour
{
    [Header("Target")]
    public HealthSystem healthSystem;
    
    [Header("Colors")]
    public Color healthyColor = new Color(0.8f, 0.2f, 0.2f);  // Red (health bars are red!)
    public Color lowColor = new Color(0.5f, 0.1f, 0.1f);      // Dark red when critical
    public float lowThreshold = 0.25f;
    
    private Image barImage;
    private float originalWidth;
    
    void Awake()
    {
        barImage = GetComponent<Image>();
        
        // Force red - bypass any serialized value issues
        healthyColor = new Color(0.8f, 0.2f, 0.2f, 1f);
        lowColor = new Color(0.5f, 0.1f, 0.1f, 1f);
        
        if (barImage != null)
        {
            barImage.color = healthyColor;
        }
    }
    
    void Start()
    {
        if (barImage == null)
        {
            Debug.LogError("[HealthBar] No Image component found!");
            return;
        }
        
        originalWidth = GetComponent<RectTransform>().sizeDelta.x;
        
        // Find HealthSystem if not assigned
        if (healthSystem == null)
        {
            healthSystem = FindObjectOfType<HealthSystem>();
        }
        
        if (healthSystem != null)
        {
            // Subscribe to events
            healthSystem.OnHealthChanged += UpdateBar;
            // Initial update
            UpdateBar(healthSystem.currentHealth, healthSystem.maxHealth);
            Debug.Log("[HealthBar] Connected to HealthSystem");
        }
        else
        {
            Debug.LogWarning("[HealthBar] No HealthSystem found");
        }
    }
    
    void OnDestroy()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= UpdateBar;
        }
    }
    
    void UpdateBar(float current, float max)
    {
        float percent = current / max;
        
        // Scale X from left pivot
        transform.localScale = new Vector3(percent, 1f, 1f);
        
        // Color based on health level
        barImage.color = percent <= lowThreshold ? lowColor : healthyColor;
        
        Debug.Log($"[HealthBar] HP: {current:F0}/{max:F0} ({percent*100:F0}%)");
    }
    
    /// <summary>
    /// Manual update for testing without HealthSystem
    /// </summary>
    public void SetHealth(float percent)
    {
        transform.localScale = new Vector3(Mathf.Clamp01(percent), 1f, 1f);
        barImage.color = percent <= lowThreshold ? lowColor : healthyColor;
    }
}
