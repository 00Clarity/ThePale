using UnityEngine;

/// <summary>
/// Consumable items like potions, food, scrolls.
/// </summary>
[CreateAssetMenu(fileName = "NewConsumable", menuName = "THE PALE/Items/Consumable")]
public class ConsumableData : ItemData
{
    [Header("Consumable Type")]
    public ConsumableType consumableType = ConsumableType.Potion;
    
    [Header("Effects")]
    public float healthRestore = 0f;
    public float staminaRestore = 0f;
    public float effectDuration = 0f;  // For buffs
    
    [Header("Buffs (if duration > 0)")]
    public float damageBonus = 0f;
    public float defenseBonus = 0f;
    public float speedBonus = 0f;
    
    private void OnEnable()
    {
        itemType = ItemType.Consumable;
        isStackable = true;
        maxStackSize = 20;
    }
    
    public override bool Use(GameObject user)
    {
        bool used = false;
        
        // Health restore
        if (healthRestore > 0)
        {
            HealthSystem health = user.GetComponent<HealthSystem>();
            if (health != null && health.currentHealth < health.maxHealth)
            {
                health.Heal(healthRestore);
                Debug.Log($"[Consumable] {itemName} restored {healthRestore} HP");
                used = true;
            }
        }
        
        // Stamina restore
        if (staminaRestore > 0)
        {
            PlayerController player = user.GetComponent<PlayerController>();
            if (player != null && player.stamina < player.MaxStamina)
            {
                player.stamina = Mathf.Min(player.stamina + staminaRestore, player.MaxStamina);
                Debug.Log($"[Consumable] {itemName} restored {staminaRestore} stamina");
                used = true;
            }
        }
        
        // Buffs would go here (need a buff system)
        if (effectDuration > 0)
        {
            Debug.Log($"[Consumable] {itemName} buff for {effectDuration}s (buff system TODO)");
            used = true;
        }
        
        return used;
    }
}

public enum ConsumableType
{
    Potion,
    Food,
    Scroll,
    Throwable
}
