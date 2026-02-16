using UnityEngine;

/// <summary>
/// Base ScriptableObject for all items.
/// Extend this for specific item types.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "THE PALE/Items/Generic Item")]
public class ItemData : ScriptableObject
{
    [Header("Identity")]
    public string itemName = "Unknown Item";
    [TextArea(2, 4)]
    public string description = "";
    public Sprite icon;
    
    [Header("Properties")]
    public ItemType itemType = ItemType.Misc;
    public ItemRarity rarity = ItemRarity.Common;
    public bool isStackable = false;
    public int maxStackSize = 1;
    public EquipmentSlot equipSlot = EquipmentSlot.None;  // If not None, item can be equipped
    
    [Header("World")]
    public GameObject worldPrefab;  // Prefab when dropped in world
    
    [Header("Value")]
    public int baseValue = 1;  // For trading/selling
    
    /// <summary>
    /// Override in subclasses to define use behavior
    /// </summary>
    public virtual bool Use(GameObject user)
    {
        Debug.Log($"[Item] Used {itemName} - no effect defined");
        return false;
    }
    
    /// <summary>
    /// Get display color based on rarity
    /// </summary>
    public Color GetRarityColor()
    {
        return rarity switch
        {
            ItemRarity.Common => Color.white,
            ItemRarity.Uncommon => new Color(0.2f, 0.8f, 0.2f),     // Green
            ItemRarity.Rare => new Color(0.2f, 0.4f, 1f),           // Blue
            ItemRarity.Epic => new Color(0.6f, 0.2f, 0.8f),         // Purple
            ItemRarity.Legendary => new Color(1f, 0.6f, 0.1f),      // Orange
            _ => Color.gray
        };
    }
}

public enum ItemType
{
    Weapon,
    Armor,
    Consumable,
    Material,
    Key,
    Misc
}

public enum EquipmentSlot
{
    None,
    Head,
    Chest,
    Legs,
    Shoes,
    Weapon,
    Shield
}

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}
