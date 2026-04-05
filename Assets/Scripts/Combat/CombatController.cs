using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// Player combat: New Input System (matches <see cref="PlayerController"/>), block, weapon data.
/// Forward movement + primary attack = Thrust; otherwise Overhead (GDD §3.2 first slice).
/// </summary>
public class CombatController : MonoBehaviour
{
    [Header("Equipped Weapon")]
    public WeaponData equippedWeapon;
    
    [Header("Combat State")]
    public bool isAttacking = false;
    public bool isBlocking = false;
    public bool canAttack = true;
    
    [Header("Directional melee")]
    [Tooltip("MoveInput.y must be at least this to count as Forward + Attack (Thrust).")]
    [Range(0.1f, 1f)]
    [SerializeField] private float forwardAttackThreshold = 0.35f;
    
    [Header("Block Settings")]
    [Range(0f, 1f)]
    public float blockDamageReduction = 0.7f;
    
    [Header("Debug")]
    public bool showDebugGizmos = true;
    
    /// <summary>Last attack kind used in the current or most recent swing (for VFX/anim hooks).</summary>
    public MeleeAttackKind LastMeleeAttackKind { get; private set; } = MeleeAttackKind.Overhead;
    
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
        
        if (equippedWeapon == null)
            Debug.Log("[Combat] No weapon equipped, using fists");
    }
    
    void Update()
    {
        HandleInput();
        
        if (isBlocking && equippedWeapon != null)
        {
            float drain = equippedWeapon.blockStaminaDrain * Time.deltaTime;
            if (playerController != null && playerController.stamina >= drain)
            {
                playerController.stamina -= drain;
            }
            else
                isBlocking = false;
        }
    }
    
    void HandleInput()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            isBlocking = false;
            return;
        }
        
        var mouse = Mouse.current;
        if (mouse == null)
            return;
        
        if (mouse.leftButton.wasPressedThisFrame && canAttack && !isBlocking)
            TryAttack();
        
        if (mouse.rightButton.isPressed && !isAttacking)
            isBlocking = true;
        else
            isBlocking = false;
    }
    
    MeleeAttackKind ResolveMeleeAttackKind()
    {
        if (playerController == null)
            return MeleeAttackKind.Overhead;
        return playerController.MoveInput.y >= forwardAttackThreshold
            ? MeleeAttackKind.Thrust
            : MeleeAttackKind.Overhead;
    }
    
    void TryAttack()
    {
        float staminaCost = equippedWeapon != null ? equippedWeapon.staminaCost : 10f;
        
        if (playerController != null && playerController.stamina < staminaCost)
        {
            Debug.Log("[Combat] Not enough stamina to attack");
            return;
        }
        
        if (playerController != null)
            playerController.stamina -= staminaCost;
        
        LastMeleeAttackKind = ResolveMeleeAttackKind();
        
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);
        attackCoroutine = StartCoroutine(AttackSequence(LastMeleeAttackKind));
    }
    
    IEnumerator AttackSequence(MeleeAttackKind kind)
    {
        isAttacking = true;
        canAttack = false;
        
        float windupTime = equippedWeapon != null ? equippedWeapon.windupTime : 0.1f;
        float recoveryTime = equippedWeapon != null ? equippedWeapon.recoveryTime : 0.2f;
        
        Debug.Log($"[Combat] {kind} windup...");
        
        yield return new WaitForSeconds(windupTime);
        
        PerformHitDetection(kind);
        
        Debug.Log($"[Combat] {kind} recovery...");
        
        yield return new WaitForSeconds(recoveryTime);
        
        isAttacking = false;
        canAttack = true;
    }
    
    void PerformHitDetection(MeleeAttackKind kind)
    {
        float range = equippedWeapon != null ? equippedWeapon.attackRange : 2.5f;
        float halfAngle = equippedWeapon != null ? equippedWeapon.attackAngle * 0.5f : 45f;
        float damage = equippedWeapon != null ? equippedWeapon.RollDamage() : 10f;
        
        if (kind == MeleeAttackKind.Thrust)
        {
            range *= equippedWeapon != null ? equippedWeapon.thrustRangeMultiplier : 1.2f;
            halfAngle = (equippedWeapon != null ? equippedWeapon.thrustAttackAngle : 36f) * 0.5f;
            damage *= equippedWeapon != null ? equippedWeapon.thrustDamageMultiplier : 1f;
        }
        else
        {
            damage *= equippedWeapon != null ? equippedWeapon.overheadDamageMultiplier : 1.1f;
        }
        
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Collider[] hits = Physics.OverlapSphere(origin, range);
        
        DamageType dmgType = equippedWeapon != null ? equippedWeapon.damageType : DamageType.Physical;
        
        foreach (var hit in hits)
        {
            if (hit.gameObject == gameObject) continue;
            
            Vector3 dirToTarget = (hit.transform.position - origin).normalized;
            dirToTarget.y = 0f;
            if (dirToTarget.sqrMagnitude < 0.001f) continue;
            dirToTarget.Normalize();
            
            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude < 0.001f) continue;
            forwardFlat.Normalize();
            
            float angleToTarget = Vector3.Angle(forwardFlat, dirToTarget);
            if (angleToTarget > halfAngle) continue;
            
            HealthSystem targetHealth = hit.GetComponent<HealthSystem>();
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(damage, dmgType);
                Debug.Log($"[Combat] {kind} hit {hit.gameObject.name} for {damage:F1}");
            }
        }
    }
    
    public float ModifyIncomingDamage(float damage)
    {
        if (isBlocking)
            return damage * (1f - blockDamageReduction);
        return damage;
    }
    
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
        
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
        Gizmos.DrawWireSphere(origin, range);
        
        Gizmos.color = Color.red;
        Vector3 leftDir = Quaternion.Euler(0, -angle / 2f, 0) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0, angle / 2f, 0) * transform.forward;
        Gizmos.DrawRay(origin, leftDir * range);
        Gizmos.DrawRay(origin, rightDir * range);
    }
}
