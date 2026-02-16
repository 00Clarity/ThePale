using UnityEngine;

/// <summary>
/// Weapon item that can be stored in inventory and equipped.
/// </summary>
[CreateAssetMenu(fileName = "NewWeaponItem", menuName = "THE PALE/Items/Weapon Item")]
public class WeaponItem : ItemData
{
    [Header("Weapon Stats")]
    public float baseDamage = 10f;
    public float critMultiplier = 1.5f;
    [Range(0f, 1f)]
    public float critChance = 0.1f;
    public float attackRange = 2f;
    public float attackAngle = 60f;
    public float staminaCost = 15f;
    public float windupTime = 0.2f;
    public float recoveryTime = 0.3f;
    public WeaponType weaponType = WeaponType.OneHanded;
    public DamageType damageType = DamageType.Physical;
    
    private void OnEnable()
    {
        itemType = ItemType.Weapon;
        equipSlot = EquipmentSlot.Weapon;
        isStackable = false;
    }
    
    /// <summary>
    /// Convert to WeaponData for the combat system
    /// </summary>
    public WeaponData ToWeaponData()
    {
        WeaponData data = ScriptableObject.CreateInstance<WeaponData>();
        data.weaponName = itemName;
        data.baseDamage = baseDamage;
        data.critMultiplier = critMultiplier;
        data.critChance = critChance;
        data.attackRange = attackRange;
        data.attackAngle = attackAngle;
        data.staminaCost = staminaCost;
        data.windupTime = windupTime;
        data.recoveryTime = recoveryTime;
        data.type = weaponType;
        data.damageType = damageType;
        return data;
    }
    
    public override bool Use(GameObject user)
    {
        // Equip the weapon
        EquipmentManager equipment = user.GetComponent<EquipmentManager>();
        if (equipment != null)
        {
            WeaponData weaponData = ToWeaponData();
            equipment.EquipWeapon(weaponData);
            
            // Store reference to this item for unequipping later
            equipment.equippedWeaponItem = this;
            
            Debug.Log($"[WeaponItem] Equipped {itemName}");
            return true;
        }
        return false;
    }
}
