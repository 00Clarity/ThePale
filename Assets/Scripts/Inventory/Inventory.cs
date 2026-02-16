using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Player inventory - holds items and manages slots.
/// </summary>
public class Inventory : MonoBehaviour
{
    [Header("Settings")]
    public int maxSlots = 20;
    
    [Header("Debug")]
    public bool logActions = true;
    
    // Inventory data
    private List<InventorySlot> slots = new List<InventorySlot>();
    
    // Events
    public event Action<InventorySlot> OnItemAdded;
    public event Action<InventorySlot> OnItemRemoved;
    public event Action OnInventoryChanged;
    
    public IReadOnlyList<InventorySlot> Slots => slots;
    public int SlotCount => slots.Count;
    public int FreeSlots => maxSlots - slots.Count;
    
    void Awake()
    {
        // Initialize empty inventory
        slots = new List<InventorySlot>();
    }
    
    /// <summary>
    /// Add an item to inventory. Returns true if successful.
    /// </summary>
    public bool AddItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        
        // Try to stack with existing items first
        if (item.isStackable)
        {
            foreach (var slot in slots)
            {
                if (slot.item == item && slot.amount < item.maxStackSize)
                {
                    int canAdd = Mathf.Min(amount, item.maxStackSize - slot.amount);
                    slot.amount += canAdd;
                    amount -= canAdd;
                    
                    if (logActions)
                        Debug.Log($"[Inventory] Stacked {canAdd}x {item.itemName} (total: {slot.amount})");
                    
                    OnItemAdded?.Invoke(slot);
                    OnInventoryChanged?.Invoke();
                    
                    if (amount <= 0) return true;
                }
            }
        }
        
        // Add to new slots
        while (amount > 0 && slots.Count < maxSlots)
        {
            int toAdd = item.isStackable ? Mathf.Min(amount, item.maxStackSize) : 1;
            var newSlot = new InventorySlot(item, toAdd);
            slots.Add(newSlot);
            amount -= toAdd;
            
            if (logActions)
                Debug.Log($"[Inventory] Added {toAdd}x {item.itemName} to new slot");
            
            OnItemAdded?.Invoke(newSlot);
            OnInventoryChanged?.Invoke();
        }
        
        if (amount > 0)
        {
            Debug.LogWarning($"[Inventory] No room for {amount}x {item.itemName}!");
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// Remove an item from inventory. Returns true if successful.
    /// </summary>
    public bool RemoveItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        
        int remaining = amount;
        
        for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            if (slots[i].item == item)
            {
                int toRemove = Mathf.Min(remaining, slots[i].amount);
                slots[i].amount -= toRemove;
                remaining -= toRemove;
                
                if (slots[i].amount <= 0)
                {
                    OnItemRemoved?.Invoke(slots[i]);
                    slots.RemoveAt(i);
                }
                
                OnInventoryChanged?.Invoke();
            }
        }
        
        if (remaining > 0)
        {
            Debug.LogWarning($"[Inventory] Could only remove {amount - remaining}x {item.itemName}");
            return false;
        }
        
        if (logActions)
            Debug.Log($"[Inventory] Removed {amount}x {item.itemName}");
        
        return true;
    }
    
    /// <summary>
    /// Check if inventory contains at least 'amount' of an item
    /// </summary>
    public bool HasItem(ItemData item, int amount = 1)
    {
        return GetItemCount(item) >= amount;
    }
    
    /// <summary>
    /// Get total count of an item across all stacks
    /// </summary>
    public int GetItemCount(ItemData item)
    {
        int count = 0;
        foreach (var slot in slots)
        {
            if (slot.item == item)
                count += slot.amount;
        }
        return count;
    }
    
    /// <summary>
    /// Use an item (consumable, etc.)
    /// </summary>
    public bool UseItem(ItemData item)
    {
        if (!HasItem(item)) return false;
        
        if (item.Use(gameObject))
        {
            RemoveItem(item, 1);
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// Use item at specific slot index
    /// </summary>
    public bool UseItemAtSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slots.Count) return false;
        return UseItem(slots[slotIndex].item);
    }
    
    /// <summary>
    /// Get slot at index
    /// </summary>
    public InventorySlot GetSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return null;
        return slots[index];
    }
    
    /// <summary>
    /// Clear entire inventory
    /// </summary>
    public void Clear()
    {
        slots.Clear();
        OnInventoryChanged?.Invoke();
        
        if (logActions)
            Debug.Log("[Inventory] Cleared");
    }
    
    /// <summary>
    /// Debug: List all items
    /// </summary>
    [ContextMenu("Debug: List Items")]
    public void DebugListItems()
    {
        Debug.Log($"[Inventory] {slots.Count}/{maxSlots} slots used:");
        foreach (var slot in slots)
        {
            Debug.Log($"  - {slot.amount}x {slot.item.itemName}");
        }
    }
}

/// <summary>
/// Single inventory slot
/// </summary>
[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int amount;
    
    public InventorySlot(ItemData item, int amount = 1)
    {
        this.item = item;
        this.amount = amount;
    }
    
    public bool IsEmpty => item == null || amount <= 0;
}
