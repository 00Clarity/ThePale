using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Simple Inventory UI - toggle with I key, click items to use.
/// Creates itself on first open if needed.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("Settings")]
    public KeyCode toggleKey = KeyCode.I;
    
    [Header("Runtime")]
    public bool isOpen = false;
    
    // References
    private Inventory inventory;
    private PlayerController playerController;
    private GameObject panel;
    private List<SlotButton> slots = new List<SlotButton>();
    
    private static InventoryUI instance;
    
    void Awake()
    {
        // Singleton - destroy duplicates
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }
    
    void Start()
    {
        // Find player references
        FindReferences();
    }
    
    void FindReferences()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            inventory = player.GetComponent<Inventory>();
            playerController = player.GetComponent<PlayerController>();
            
            if (inventory != null)
            {
                inventory.OnInventoryChanged += RefreshSlots;
            }
        }
    }
    
    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (isOpen)
                Close();
            else
                Open();
        }
        
        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }
    
    public void Open()
    {
        if (inventory == null) FindReferences();
        
        // Create panel if needed
        if (panel == null)
        {
            CreatePanel();
        }
        
        isOpen = true;
        panel.SetActive(true);
        RefreshSlots();
        
        // Show cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        if (playerController != null)
            playerController.canLook = false;
        
        Debug.Log("[InventoryUI] Opened");
    }
    
    public void Close()
    {
        isOpen = false;
        if (panel != null)
            panel.SetActive(false);
        
        // Hide cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        if (playerController != null)
            playerController.canLook = true;
        
        Debug.Log("[InventoryUI] Closed");
    }
    
    void RefreshSlots()
    {
        if (inventory == null || slots.Count == 0) return;
        
        var items = inventory.Slots;
        
        for (int i = 0; i < slots.Count; i++)
        {
            if (i < items.Count && items[i].item != null)
            {
                slots[i].SetItem(items[i].item.itemName, items[i].amount, items[i].item.GetRarityColor());
            }
            else
            {
                slots[i].Clear();
            }
        }
    }
    
    void CreatePanel()
    {
        // Find canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[InventoryUI] No Canvas found!");
            return;
        }
        
        // Ensure canvas has GraphicRaycaster for click detection
        if (canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            Debug.Log("[InventoryUI] Added GraphicRaycaster to canvas");
        }
        
        // Ensure EventSystem exists
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("[InventoryUI] Created EventSystem");
        }
        
        // Main panel
        panel = new GameObject("InventoryPanel");
        panel.transform.SetParent(canvas.transform, false);
        
        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(420, 320);
        
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.1f, 0.15f, 0.95f);
        
        // Title
        GameObject title = new GameObject("Title");
        title.transform.SetParent(panel.transform, false);
        
        RectTransform titleRect = title.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -5);
        titleRect.sizeDelta = new Vector2(0, 30);
        
        Text titleText = title.AddComponent<Text>();
        titleText.text = "INVENTORY - Press I to close";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 16;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        
        // Slots grid
        int cols = 5;
        int rows = 4;
        float slotSize = 60f;
        float spacing = 10f;
        float startX = -((cols - 1) * (slotSize + spacing)) / 2f;
        float startY = 80f;
        
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                int index = row * cols + col;
                float x = startX + col * (slotSize + spacing);
                float y = startY - row * (slotSize + spacing);
                
                CreateSlot(index, new Vector2(x, y), slotSize);
            }
        }
        
        Debug.Log($"[InventoryUI] Created panel with {slots.Count} slots");
    }
    
    void CreateSlot(int index, Vector2 pos, float size)
    {
        GameObject slot = new GameObject($"Slot_{index}");
        slot.transform.SetParent(panel.transform, false);
        
        RectTransform rect = slot.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(size, size);
        
        Image bg = slot.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.25f, 1f);
        
        // Icon area
        GameObject icon = new GameObject("Icon");
        icon.transform.SetParent(slot.transform, false);
        
        RectTransform iconRect = icon.AddComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(4, 16);
        iconRect.offsetMax = new Vector2(-4, -4);
        
        Image iconImg = icon.AddComponent<Image>();
        iconImg.color = Color.clear;
        
        // Label
        GameObject label = new GameObject("Label");
        label.transform.SetParent(slot.transform, false);
        
        RectTransform labelRect = label.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0);
        labelRect.pivot = new Vector2(0.5f, 0);
        labelRect.anchoredPosition = new Vector2(0, 2);
        labelRect.sizeDelta = new Vector2(0, 14);
        
        Text labelText = label.AddComponent<Text>();
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 10;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.white;
        
        // Button
        Button btn = slot.AddComponent<Button>();
        int capturedIndex = index;
        btn.onClick.AddListener(() => OnSlotClick(capturedIndex));
        
        // Store reference
        SlotButton slotBtn = new SlotButton { iconImage = iconImg, labelText = labelText };
        slots.Add(slotBtn);
    }
    
    void OnSlotClick(int index)
    {
        Debug.Log($"[InventoryUI] Slot {index} clicked!");
        
        if (inventory == null)
        {
            Debug.Log("[InventoryUI] No inventory reference!");
            FindReferences();
            return;
        }
        
        var items = inventory.Slots;
        Debug.Log($"[InventoryUI] Inventory has {items.Count} items");
        
        if (index >= items.Count)
        {
            Debug.Log($"[InventoryUI] Slot {index} is empty (only {items.Count} items)");
            return;
        }
        
        var slot = items[index];
        if (slot.item == null)
        {
            Debug.Log("[InventoryUI] Slot item is null");
            return;
        }
        
        Debug.Log($"[InventoryUI] Trying to use {slot.item.itemName} (equipSlot: {slot.item.equipSlot})");
        
        // If item is equippable, equip it instead of using
        if (slot.item.equipSlot != EquipmentSlot.None)
        {
            // Find player and equip
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                // Use the item (which will equip it)
                if (slot.item.Use(player))
                {
                    // Remove from inventory after equipping
                    inventory.RemoveItem(slot.item, 1);
                    Debug.Log($"[InventoryUI] Equipped {slot.item.itemName}");
                    RefreshSlots();
                    return;
                }
            }
        }
        
        // Regular consumable - use it
        if (inventory.UseItemAtSlot(index))
        {
            Debug.Log($"[InventoryUI] Successfully used {slot.item.itemName}");
            RefreshSlots();
        }
        else
        {
            Debug.Log($"[InventoryUI] Failed to use {slot.item.itemName}");
        }
    }
    
    void OnDestroy()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= RefreshSlots;
        
        if (instance == this)
            instance = null;
    }
    
    class SlotButton
    {
        public Image iconImage;
        public Text labelText;
        
        public void SetItem(string name, int amount, Color color)
        {
            iconImage.color = color;
            labelText.text = amount > 1 ? $"{name.Substring(0, Mathf.Min(3, name.Length))} x{amount}" : name.Substring(0, Mathf.Min(6, name.Length));
        }
        
        public void Clear()
        {
            iconImage.color = Color.clear;
            labelText.text = "";
        }
    }
}
