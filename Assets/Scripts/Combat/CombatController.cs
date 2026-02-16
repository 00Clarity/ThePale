using UnityEngine;
using System.Collections;

/// <summary>
/// Handles player combat: attacking, blocking, weapon switching.
/// Requires PlayerController for stamina access.
/// </summary>
public class CombatController : MonoBehaviour
{
    [Header("Equipped Weapon")]
    public WeaponData equippedWeapon;
    
    [Header("Combat State")]
    public bool isAttacking = false;
    public bool isBlocking = false;
    public bool canAttack = true;
    
    [Header("Block Settings")]
    [Range(0f, 1f)]
    public float blockDamageReduction = 0.7f;  // 70% damage blocked
    
    [Header("Debug")]
    public bool showDebugGizmos = true;
    
    private PlayerController playerController;
    private HealthSystem healthSystem;
    private Camera playerCamera;
    private Coroutine attackCoroutine;
    
    void Start()
    {
        playerController = GetComponent<PlayerController>();
        healthSystem = GetComponent<HealthSystem>();
        playerCamera = GetComponentInChildren<Camera>();
        
        if (playerController == null)
            Debug.LogError("[Combat] No PlayerController found!");
        
        // Create default weapon if none equipped
        if (equippedWeapon == null)
        {
            Debug.Log("[Combat] No weapon equipped, using fists");
        }
    }
    
    void Update()
    {
        HandleInput();
        
        // Blocking drains stamina
        if (isBlocking && equippedWeapon != null)
        {
            float drain = equippedWeapon.blockStaminaDrain * Time.deltaTime;
            if (playerController != null && playerController.stamina >= drain)
            {
                playerController.stamina -= drain;
            }
            else
            {
                // Out of stamina, force stop blocking
                isBlocking = false;
            }
        }
    }
    
    void HandleInput()
    {
        // Don't process combat input when UI is open (cursor unlocked)
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            isBlocking = false;
            return;
        }
        
        // Left click = Attack
        if (Input.GetMouseButtonDown(0) && canAttack && !isBlocking)
        {
            TryAttack();
        }
        
        // Right click = Block (hold)
        if (Input.GetMouseButton(1) && !isAttacking)
        {
            isBlocking = true;
        }
        else
        {
            isBlocking = false;
        }
    }
    
    void TryAttack()
    {
        float staminaCost = equippedWeapon != null ? equippedWeapon.staminaCost : 10f;
        
        // Check stamina
        if (playerController != null && playerController.stamina < staminaCost)
        {
            Debug.Log("[Combat] Not enough stamina to attack");
            return;
        }
        
        // Consume stamina
        if (playerController != null)
        {
            playerController.stamina -= staminaCost;
        }
        
        // Start attack
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
        attackCoroutine = StartCoroutine(AttackSequence());
    }
    
    IEnumerator AttackSequence()
    {
        isAttacking = true;
        canAttack = false;
        
        float windupTime = equippedWeapon != null ? equippedWeapon.windupTime : 0.1f;
        float recoveryTime = equippedWeapon != null ? equippedWeapon.recoveryTime : 0.2f;
        
        Debug.Log("[Combat] Attack windup...");
        
        // Windup phase
        yield return new WaitForSeconds(windupTime);
        
        // Deal damage at the peak of the swing
        PerformHitDetection();
        
        Debug.Log("[Combat] Attack recovery...");
        
        // Recovery phase
        yield return new WaitForSeconds(recoveryTime);
        
        isAttacking = false;
        canAttack = true;
    }
    
    void PerformHitDetection()
    {
        float range = equippedWeapon != null ? equippedWeapon.attackRange : 2.5f;
        float angle = equippedWeapon != null ? equippedWeapon.attackAngle : 90f;
        float damage = equippedWeapon != null ? equippedWeapon.RollDamage() : 10f;
        
        // Find all colliders in range
        Collider[] hits = Physics.OverlapSphere(transform.position, range);
        
        foreach (var hit in hits)
        {
            // Don't hit self
            if (hit.gameObject == gameObject) continue;
            
            // Check if target is in front of player (within attack angle)
            Vector3 dirToTarget = (hit.transform.position - transform.position).normalized;
            float angleToTarget = Vector3.Angle(transform.forward, dirToTarget);
            
            if (angleToTarget <= angle / 2f)
            {
                // Check for HealthSystem
                HealthSystem targetHealth = hit.GetComponent<HealthSystem>();
                if (targetHealth != null)
                {
                    DamageType dmgType = equippedWeapon != null ? equippedWeapon.damageType : DamageType.Physical;
                    targetHealth.TakeDamage(damage, dmgType);
                    Debug.Log($"[Combat] Hit {hit.gameObject.name} for {damage:F1} damage");
                }
            }
        }
    }
    
    /// <summary>
    /// Called when this entity takes damage while blocking
    /// </summary>
    public float ModifyIncomingDamage(float damage)
    {
        if (isBlocking)
        {
            return damage * (1f - blockDamageReduction);
        }
        return damage;
    }
    
    /// <summary>
    /// Equip a new weapon
    /// </summary>
    public void EquipWeapon(WeaponData weapon)
    {
        equippedWeapon = weapon;
        Debug.Log($"[Combat] Equipped {weapon.weaponName}");
    }
    
    void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos) return;
        
        float range = equippedWeapon != null ? equippedWeapon.attackRange : 1.5f;
        float angle = equippedWeapon != null ? equippedWeapon.attackAngle : 60f;
        
        // Draw attack range sphere
        Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, range);
        
        // Draw attack arc
        Gizmos.color = Color.red;
        Vector3 leftDir = Quaternion.Euler(0, -angle/2, 0) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0, angle/2, 0) * transform.forward;
        Gizmos.DrawRay(transform.position, leftDir * range);
        Gizmos.DrawRay(transform.position, rightDir * range);
    }
}
