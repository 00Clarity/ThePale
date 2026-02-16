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
