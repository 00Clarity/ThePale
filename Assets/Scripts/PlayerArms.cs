using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// First-person player arms controller with idle sway and punch attack.
/// Attach to the arms model, parent it to the Main Camera.
/// </summary>
public class PlayerArms : MonoBehaviour
{
    [Header("Positioning")]
    public Vector3 idlePosition = new Vector3(0f, -0.3f, 0.4f);
    public Vector3 idleRotation = new Vector3(0f, 0f, 0f);
    
    [Header("Idle Sway")]
    public float swayAmount = 0.02f;
    public float swaySpeed = 1.5f;
    public float breathAmount = 0.01f;
    public float breathSpeed = 2f;
    
    [Header("Punch Attack")]
    public float punchDistance = 0.5f;
    public float punchSpeed = 15f;
    public float punchReturnSpeed = 8f;
    public float punchCooldown = 0.4f;
    public float punchDamage = 25f;
    public float punchRange = 2f;
    public LayerMask hitLayers = -1;
    
    [Header("Audio")]
    public AudioClip punchSwingSound;
    public AudioClip punchHitSound;
    
    private Vector3 basePosition;
    private Vector3 currentPosition;
    private Quaternion baseRotation;
    private float punchTimer = 0f;
    private float punchProgress = 0f;
    private bool isPunching = false;
    private bool punchReturning = false;
    private AudioSource audioSource;
    private Camera playerCamera;
    
    void Start()
    {
        basePosition = idlePosition;
        currentPosition = basePosition;
        baseRotation = Quaternion.Euler(idleRotation);
        
        transform.localPosition = basePosition;
        transform.localRotation = baseRotation;
        
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D sound for player
        
        playerCamera = GetComponentInParent<Camera>();
        if (playerCamera == null)
            playerCamera = Camera.main;
    }
    
    void Update()
    {
        // Cooldown timer
        if (punchTimer > 0f)
            punchTimer -= Time.deltaTime;
        
        var mouse = Mouse.current;
        if (Cursor.lockState == CursorLockMode.Locked &&
            mouse != null &&
            mouse.leftButton.wasPressedThisFrame &&
            punchTimer <= 0f &&
            !isPunching)
        {
            StartPunch();
        }
        
        // Handle punch animation
        if (isPunching)
        {
            UpdatePunch();
        }
        else
        {
            // Idle sway
            UpdateIdleSway();
        }
        
        // Apply position
        transform.localPosition = currentPosition;
    }
    
    void StartPunch()
    {
        isPunching = true;
        punchReturning = false;
        punchProgress = 0f;
        punchTimer = punchCooldown;
        
        // Play swing sound
        if (punchSwingSound != null && audioSource != null)
            audioSource.PlayOneShot(punchSwingSound);
    }
    
    void UpdatePunch()
    {
        if (!punchReturning)
        {
            // Punch forward
            punchProgress += Time.deltaTime * punchSpeed;
            
            if (punchProgress >= 1f)
            {
                punchProgress = 1f;
                punchReturning = true;
                
                // Do hit detection at peak of punch
                CheckPunchHit();
            }
        }
        else
        {
            // Return to idle
            punchProgress -= Time.deltaTime * punchReturnSpeed;
            
            if (punchProgress <= 0f)
            {
                punchProgress = 0f;
                isPunching = false;
                punchReturning = false;
            }
        }
        
        // Smooth punch curve (ease out, ease in)
        float t = punchReturning ? 
            EaseInQuad(punchProgress) : 
            EaseOutQuad(punchProgress);
        
        // Move arms forward
        Vector3 punchOffset = Vector3.forward * punchDistance * t;
        
        // Add slight upward arc
        punchOffset.y += Mathf.Sin(t * Mathf.PI) * 0.1f;
        
        currentPosition = basePosition + punchOffset;
    }
    
    void CheckPunchHit()
    {
        if (playerCamera == null) return;
        
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;
        
        Debug.Log($"[PlayerArms] Punching! Raycast from {ray.origin} dir {ray.direction}, range {punchRange}");
        
        if (Physics.Raycast(ray, out hit, punchRange, hitLayers))
        {
            Debug.Log($"[PlayerArms] Punch hit: {hit.collider.name} at distance {hit.distance}");
            
            // Play hit sound
            if (punchHitSound != null && audioSource != null)
                audioSource.PlayOneShot(punchHitSound);
            
            // Try to deal damage
            var damageable = hit.collider.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(punchDamage);
            }
            else
            {
                // Fallback: check for HealthSystem directly
                var health = hit.collider.GetComponent<HealthSystem>();
                if (health != null)
                {
                    health.TakeDamage(punchDamage);
                }
            }
            
            // Apply force to rigidbodies
            var rb = hit.collider.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddForce(ray.direction * 300f, ForceMode.Impulse);
            }
        }
    }
    
    void UpdateIdleSway()
    {
        float time = Time.time;
        
        // Figure-8 sway pattern
        float swayX = Mathf.Sin(time * swaySpeed) * swayAmount;
        float swayY = Mathf.Sin(time * swaySpeed * 2f) * swayAmount * 0.5f;
        
        // Breathing (up/down)
        float breath = Mathf.Sin(time * breathSpeed) * breathAmount;
        
        currentPosition = basePosition + new Vector3(swayX, swayY + breath, 0f);
    }
    
    float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
    
    float EaseInQuad(float t)
    {
        return t * t;
    }
    
    // Call this when player moves to add weapon bob
    public void AddMovementBob(float intensity)
    {
        float bob = Mathf.Sin(Time.time * 10f) * intensity * 0.02f;
        currentPosition.y += bob;
    }
}
