using UnityEngine;
using UnityEngine.InputSystem;
using System;

/// <summary>
/// First-person player controller with WASD movement, mouse look, and stamina system.
/// Uses new Input System.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 1.5f;
    
    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.3f;
    [SerializeField] private float maxLookAngle = 85f;
    [SerializeField] private Transform cameraTransform;
    
    [Header("Ground Check")]
    [SerializeField] private float groundCheckDistance = 0.2f;
    [SerializeField] private LayerMask groundMask;
    
    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float sprintDrainRate = 20f;     // per second (increased for visible drain)
    [SerializeField] private float regenRate = 10f;           // per second (out of combat)
    [SerializeField] private float combatRegenRate = 5f;      // per second (in combat)
    [SerializeField] private float regenDelay = 1f;           // seconds before regen starts
    [SerializeField] private float jumpStaminaCost = 10f;
    
    [Header("Debug")]
    [SerializeField] private bool autoTestSprint = false;     // Auto-drain stamina for testing (disable for real play)
    
    [Header("State")]
    public bool canLook = true;  // Set to false when UI is open
    
    // Components
    private CharacterController controller;
    
    // Movement State
    private Vector3 velocity;
    private float verticalRotation;
    private bool isGrounded;
    private bool isSprinting;
    
    // Stamina State
    private float currentStamina;
    private float lastStaminaUseTime;
    private bool isInCombat;
    
    // Input values
    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool jumpInput;
    private bool sprintInput;
    
    // Events for UI
    public event Action<float, float> OnStaminaChanged; // current, max
    
    // Public properties for other systems (combat, UI)
    public float stamina 
    { 
        get => currentStamina; 
        set 
        { 
            currentStamina = Mathf.Clamp(value, 0, maxStamina);
            lastStaminaUseTime = Time.time;
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }
    
    void Start()
    {
        controller = GetComponent<CharacterController>();
        currentStamina = maxStamina;
        
        // Lock and hide cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // If no camera assigned, try to find it
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
                cameraTransform = cam.transform;
            else
                Debug.LogWarning("[PlayerController] No camera assigned!");
        }
        
        // Initial UI update
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }
    
    void Update()
    {
        ReadInput();
        HandleGroundCheck();
        HandleMouseLook();
        HandleStamina();
        HandleMovement();
        HandleJump();
        ApplyGravity();
        
        // Escape to unlock cursor
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    
    private void ReadInput()
    {
        if (Keyboard.current != null)
        {
            moveInput = Vector2.zero;
            if (Keyboard.current.wKey.isPressed) moveInput.y += 1;
            if (Keyboard.current.sKey.isPressed) moveInput.y -= 1;
            if (Keyboard.current.aKey.isPressed) moveInput.x -= 1;
            if (Keyboard.current.dKey.isPressed) moveInput.x += 1;
            moveInput = moveInput.normalized;
            
            sprintInput = Keyboard.current.leftShiftKey.isPressed;
            jumpInput = Keyboard.current.spaceKey.wasPressedThisFrame;
        }
        
        if (Mouse.current != null)
        {
            lookInput = Mouse.current.delta.ReadValue();
        }
    }
    
    private void HandleGroundCheck()
    {
        isGrounded = Physics.Raycast(
            transform.position, 
            Vector3.down, 
            controller.height / 2f + groundCheckDistance,
            groundMask
        );
        
        if (!isGrounded)
            isGrounded = controller.isGrounded;
        
        if (isGrounded && velocity.y < 0)
            velocity.y = -2f;
    }
    
    private void HandleMouseLook()
    {
        if (cameraTransform == null) return;
        if (!canLook) return;  // Skip when UI is open
        
        float mouseX = lookInput.x * mouseSensitivity;
        float mouseY = lookInput.y * mouseSensitivity;
        
        transform.Rotate(Vector3.up * mouseX);
        
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }
    
    private float playerLogTimer = 0f;
    private float autoTestTimer = 0f;
    private bool autoTestDraining = true;
    
    private void HandleStamina()
    {
        float previousStamina = currentStamina;
        
        // Auto-test mode: cycle between draining and regenerating
        if (autoTestSprint)
        {
            autoTestTimer += Time.deltaTime;
            
            // Drain for 3 seconds, then regen for 3 seconds
            if (autoTestTimer > 3f)
            {
                autoTestDraining = !autoTestDraining;
                autoTestTimer = 0f;
                Debug.Log($"[Player] Auto-test: now {(autoTestDraining ? "DRAINING" : "REGENERATING")}");
            }
            
            if (autoTestDraining && currentStamina > 0)
            {
                currentStamina -= sprintDrainRate * Time.deltaTime;
                currentStamina = Mathf.Max(0, currentStamina);
                lastStaminaUseTime = Time.time;
                isSprinting = true;
            }
            else if (!autoTestDraining && Time.time > lastStaminaUseTime + regenDelay)
            {
                float regenAmount = regenRate * Time.deltaTime;
                currentStamina = Mathf.Min(maxStamina, currentStamina + regenAmount);
                isSprinting = false;
            }
        }
        else
        {
            // Normal input-based sprinting
            bool wantToSprint = sprintInput && moveInput.y > 0 && currentStamina > 0;
            isSprinting = wantToSprint;
            
            if (isSprinting)
            {
                UseStamina(sprintDrainRate * Time.deltaTime);
            }
            else if (Time.time > lastStaminaUseTime + regenDelay)
            {
                float regenAmount = (isInCombat ? combatRegenRate : regenRate) * Time.deltaTime;
                currentStamina = Mathf.Min(maxStamina, currentStamina + regenAmount);
            }
        }
        
        // Log state every second
        playerLogTimer += Time.deltaTime;
        if (playerLogTimer > 1f)
        {
            Debug.Log($"[Player] stamina={currentStamina:F1}/{maxStamina} draining={autoTestDraining} autoTest={autoTestSprint}");
            playerLogTimer = 0f;
        }
        
        // Notify UI if changed
        if (Mathf.Abs(currentStamina - previousStamina) > 0.01f)
        {
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }
    
    private void HandleMovement()
    {
        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
        
        Vector3 moveDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
        moveDirection = moveDirection.normalized * currentSpeed;
        
        controller.Move(moveDirection * Time.deltaTime);
    }
    
    private void HandleJump()
    {
        if (jumpInput && isGrounded && currentStamina >= jumpStaminaCost)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            UseStamina(jumpStaminaCost);
        }
    }
    
    private void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
    
    /// <summary>
    /// Use stamina for an action. Returns true if enough stamina was available.
    /// </summary>
    public bool UseStamina(float amount)
    {
        if (currentStamina < amount)
            return false;
            
        currentStamina -= amount;
        lastStaminaUseTime = Time.time;
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        return true;
    }
    
    /// <summary>
    /// Check if player has enough stamina for an action.
    /// </summary>
    public bool HasStamina(float amount)
    {
        return currentStamina >= amount;
    }
    
    /// <summary>
    /// Set combat state (affects stamina regen rate).
    /// </summary>
    public void SetInCombat(bool inCombat)
    {
        isInCombat = inCombat;
    }
    
    // Public getters
    public bool IsGrounded => isGrounded;
    public bool IsSprinting => isSprinting;
    public float CurrentSpeed => controller.velocity.magnitude;
    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public float StaminaPercent => currentStamina / maxStamina;
    public Vector2 MoveInput => moveInput;
}
