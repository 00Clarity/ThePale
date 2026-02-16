using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual component for stamina bar - scales horizontally.
/// Attach to the Fill object, not the parent.
/// </summary>
public class StaminaBarVisual : MonoBehaviour
{
    private PlayerController player;
    private RectTransform rectTransform;
    private Image image;
    private float currentScale = 1f;
    
    [SerializeField] private float smoothSpeed = 8f;
    [SerializeField] private Color fullColor = new Color(0.2f, 0.8f, 0.2f);
    [SerializeField] private Color lowColor = new Color(0.8f, 0.2f, 0.2f);
    
    void Awake()
    {
        image = GetComponent<Image>();
        
        // Force green - bypass any serialized value issues
        fullColor = new Color(0.2f, 0.8f, 0.2f, 1f);
        lowColor = new Color(0.8f, 0.2f, 0.2f, 1f);
        
        if (image != null)
        {
            image.color = fullColor;
        }
    }
    
    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        if (image == null) image = GetComponent<Image>();
        
        // Set pivot to left so scale shrinks from right
        rectTransform.pivot = new Vector2(0f, 0.5f);
        
        Debug.Log("[StaminaBarVisual] INITIALIZED - pivot set to left");
    }
    
    void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player != null) Debug.Log("[StaminaBarVisual] Found player");
            return;
        }
        
        float target = player.StaminaPercent;
        currentScale = Mathf.Lerp(currentScale, target, smoothSpeed * Time.deltaTime);
        
        // Scale X axis
        transform.localScale = new Vector3(currentScale, 1f, 1f);
        
        // Color
        if (image != null)
            image.color = currentScale < 0.25f ? lowColor : fullColor;
        
        // Logging disabled - was flooding console
    }
}
