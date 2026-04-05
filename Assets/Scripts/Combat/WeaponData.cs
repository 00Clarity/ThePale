using UnityEngine;

/// <summary>
/// ScriptableObject defining weapon stats and behavior.
/// Create via Assets > Create > THE PALE > Weapon
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "THE PALE/Weapon")]
public class WeaponData : ScriptableObject
{
    [Header("Identity")]
    public string weaponName = "Unnamed Weapon";
    public Sprite icon;
    
    [Header("Damage")]
    public float baseDamage = 10f;
    public float critMultiplier = 1.5f;
    [Range(0f, 1f)]
    public float critChance = 0.1f;
    
    [Header("Speed & Timing")]
    public float attackSpeed = 1f;           // Attacks per second
    public float windupTime = 0.2f;          // Time before damage applies
    public float recoveryTime = 0.3f;        // Time after attack before next action
    
    [Header("Stamina")]
    public float staminaCost = 15f;          // Stamina per attack
    public float blockStaminaDrain = 5f;     // Stamina per second while blocking
    
    [Header("Range")]
    public float attackRange = 2f;           // Melee reach
    public float attackAngle = 60f;          // Arc in front of player (Overhead / default swing)
    
    [Header("Attack shape (GDD §3.2)")]
    [Tooltip("Damage multiplier when attack is Overhead (standing / no forward input).")]
    public float overheadDamageMultiplier = 1.1f;
    [Tooltip("Damage multiplier for Forward + Attack (Thrust).")]
    public float thrustDamageMultiplier = 1f;
    [Tooltip("Reach multiplier for Thrust (narrow stab).")]
    public float thrustRangeMultiplier = 1.2f;
    [Tooltip("Total cone angle in degrees for Thrust hit check.")]
    public float thrustAttackAngle = 36f;
    
    [Header("Type")]
    public WeaponType type = WeaponType.OneHanded;
    public DamageType damageType = DamageType.Physical;
    
    /// <summary>
    /// Calculate damage with crit roll
    /// </summary>
    public float RollDamage()
    {
        bool isCrit = Random.value < critChance;
        return isCrit ? baseDamage * critMultiplier : baseDamage;
    }
    
    /// <summary>
    /// Total time for one attack cycle
    /// </summary>
    public float TotalAttackTime => windupTime + recoveryTime;
}
