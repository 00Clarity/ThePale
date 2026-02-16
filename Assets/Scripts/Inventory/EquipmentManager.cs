using UnityEngine;
using System;

/// <summary>
/// Manages equipped items (weapon, armor, accessories).
/// Works with Inventory and CombatController.
/// </summary>
public class EquipmentManager : MonoBehaviour
{
    [Header("Equipment Slots")]
    public WeaponData equippedWeapon;
    public WeaponItem equippedWeaponItem;  // The inventory item for the weapon
    public ItemData equippedHelmet;
    public ItemData equippedChest;
    public ItemData equippedLegs;
    public ItemData equippedAccessory1;  // Shield
    public ItemData equippedAccessory2;  // Shoes
    
    [Header("Stats from Equipment")]
    public float totalDefense = 0f;
    public float totalDamageBonus = 0f;
    
    // Events
    public event Action<EquipSlot, ItemData> OnEquipmentChanged;
    
    // References
    private CombatController combatController;
    private Inventory inventory;
    
    void Start()
    {
        combatController = GetComponent<CombatController>();
        inventory = GetComponent<Inventory>();
        
        // Apply starting equipment
        if (equippedWeapon != null)
        {
            EquipWeapon(equippedWeapon);
        }
        
        RecalculateStats();
    }
    
    /// <summary>
    /// Equip a weapon
    /// </summary>
    public bool EquipWeapon(WeaponData weapon)
    {
        // Unequip current weapon first - return to inventory
        if (equippedWeaponItem != null && inventory != null)
        {
            inventory.AddItem(equippedWeaponItem, 1);
            Debug.Log($"[Equipment] Returned {equippedWeaponItem.itemName} to inventory");
        }
        
        equippedWeapon = weapon;
        
        // If weapon is null, clear the item reference too
        if (weapon == null)
        {
            equippedWeaponItem = null;
        }
        
        // Update combat controller
        if (combatController != null)
        {
            combatController.equippedWeapon = weapon;
        }
        
        OnEquipmentChanged?.Invoke(EquipSlot.Weapon, equippedWeaponItem);
        RecalculateStats();
        
        Debug.Log($"[Equipment] Equipped weapon: {weapon?.weaponName ?? "Fists"}");
        return true;
    }
    
    /// <summary>
    /// Equip an item to a slot
    /// </summary>
    public bool Equip(ItemData item, EquipSlot slot)
    {
        if (item == null) return false;
        
        ItemData previous = null;
        
        switch (slot)
        {
            case EquipSlot.Helmet:
                previous = equippedHelmet;
                equippedHelmet = item;
                break;
            case EquipSlot.Chest:
                previous = equippedChest;
                equippedChest = item;
                break;
            case EquipSlot.Legs:
                previous = equippedLegs;
                equippedLegs = item;
                break;
            case EquipSlot.Accessory1:
                previous = equippedAccessory1;
                equippedAccessory1 = item;
                break;
            case EquipSlot.Accessory2:
                previous = equippedAccessory2;
                equippedAccessory2 = item;
                break;
            default:
                Debug.LogWarning($"[Equipment] Cannot equip to slot: {slot}");
                return false;
        }
        
        // Return previous item to inventory
        if (previous != null && inventory != null)
        {
            inventory.AddItem(previous, 1);
        }
        
        // Remove new item from inventory
        if (inventory != null)
        {
            inventory.RemoveItem(item, 1);
        }
        
        OnEquipmentChanged?.Invoke(slot, item);
        RecalculateStats();
        
        Debug.Log($"[Equipment] Equipped {item.itemName} to {slot}");
        return true;
    }
    
    /// <summary>
    /// Unequip item from a slot
    /// </summary>
    public bool Unequip(EquipSlot slot)
    {
        ItemData item = GetEquipped(slot);
        if (item == null) return false;
        
        // Return to inventory
        if (inventory != null)
        {
            if (!inventory.AddItem(item, 1))
            {
                Debug.LogWarning("[Equipment] Inventory full, cannot unequip!");
                return false;
            }
        }
        
        // Clear slot
        switch (slot)
        {
            case EquipSlot.Weapon:
                equippedWeapon = null;
                if (combatController != null)
                    combatController.equippedWeapon = null;
                break;
            case EquipSlot.Helmet:
                equippedHelmet = null;
                break;
            case EquipSlot.Chest:
                equippedChest = null;
                break;
            case EquipSlot.Legs:
                equippedLegs = null;
                break;
            case EquipSlot.Accessory1:
                equippedAccessory1 = null;
                break;
            case EquipSlot.Accessory2:
                equippedAccessory2 = null;
                break;
        }
        
        OnEquipmentChanged?.Invoke(slot, null);
        RecalculateStats();
        
        Debug.Log($"[Equipment] Unequipped {item.itemName}");
        return true;
    }
    
    /// <summary>
    /// Get item in a slot
    /// </summary>
    public ItemData GetEquipped(EquipSlot slot)
    {
        return slot switch
        {
            EquipSlot.Helmet => equippedHelmet,
            EquipSlot.Chest => equippedChest,
            EquipSlot.Legs => equippedLegs,
            EquipSlot.Accessory1 => equippedAccessory1,
            EquipSlot.Accessory2 => equippedAccessory2,
            _ => null
        };
    }
    
    /// <summary>
    /// Recalculate total stats from all equipment
    /// </summary>
    void RecalculateStats()
    {
        totalDefense = 0f;
        totalDamageBonus = 0f;
        
        // TODO: Add ArmorData class that has defense values
        // For now, just log what's equipped
        
        Debug.Log($"[Equipment] Stats recalculated - Defense:{totalDefense} DamageBonus:{totalDamageBonus}");
    }
    
    /// <summary>
    /// Debug: List equipped items
    /// </summary>
    [ContextMenu("Debug: List Equipment")]
    public void DebugListEquipment()
    {
        Debug.Log("[Equipment] Currently equipped:");
        Debug.Log($"  Weapon: {equippedWeapon?.weaponName ?? "Fists"}");
        Debug.Log($"  Helmet: {equippedHelmet?.itemName ?? "(empty)"}");
        Debug.Log($"  Chest: {equippedChest?.itemName ?? "(empty)"}");
        Debug.Log($"  Legs: {equippedLegs?.itemName ?? "(empty)"}");
        Debug.Log($"  Accessory1: {equippedAccessory1?.itemName ?? "(empty)"}");
        Debug.Log($"  Accessory2: {equippedAccessory2?.itemName ?? "(empty)"}");
    }
}

public enum EquipSlot
{
    Weapon,
    Helmet,
    Chest,
    Legs,
    Accessory1,
    Accessory2
}
