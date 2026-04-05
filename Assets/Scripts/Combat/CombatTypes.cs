/// <summary>
/// Shared combat interfaces and enums.
/// </summary>

/// <summary>
/// Interface for any object that can take damage.
/// </summary>
public interface IDamageable
{
    void TakeDamage(float damage);
}

/// <summary>
/// Types of damage for resistances/weaknesses.
/// </summary>
public enum DamageType
{
    Physical,
    Fire,
    Ice,
    Lightning,
    Void
}

/// <summary>
/// Weapon handling types.
/// </summary>
public enum WeaponType
{
    OneHanded,
    TwoHanded,
    DualWield,
    Fists
}

/// <summary>
/// GDD §3.2 melee attack families. Only Overhead and Thrust are resolved in combat v1.
/// </summary>
public enum MeleeAttackKind
{
    Overhead,
    Thrust,
    Slash,
    DefensiveSwing
}
