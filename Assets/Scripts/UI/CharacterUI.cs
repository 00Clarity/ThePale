using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Character equipment screen - toggle with C key.
/// Shows equipped items in 6 slots: Head, Chest, Legs, Shoes, Weapon, Shield
/// </summary>
public class CharacterUI : MonoBehaviour
{
    [Header("Settings")]
    public KeyCode toggleKey = KeyCode.C;
    
    [Header("Runtime")]
    public bool isOpen = false;
    
    // References
    private EquipmentManager equipment;
    private PlayerController playerController;
    private GameObject panel;
    private Dictionary<EquipSlot, EquipSlotUI> slotUIs = new Dictionary<EquipSlot, EquipSlotUI>();
    
    private static CharacterUI instance;
    
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }
    
    void Start()
    {
        FindReferences();
    }
    
    void FindReferences()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            equipment = player.GetComponent<EquipmentManager>();
            playerController = player.GetComponent<PlayerController>();
            
            if (equipment != null)
            {
                equipment.OnEquipmentChanged += OnEquipmentChanged;
            }
        }
    }
    
    void OnEquipmentChanged(EquipSlot slot, ItemData item)
    {
        RefreshSlots();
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
        if (equipment == null) FindReferences();
        
        if (panel == null)
        {
            CreatePanel();
        }
        
        isOpen = true;
        panel.SetActive(true);
        RefreshSlots();
        
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        if (playerController != null)
            playerController.canLook = false;
        
        Debug.Log("[CharacterUI] Opened");
    }
    
    public void Close()
    {
        isOpen = false;
        if (panel != null)
            panel.SetActive(false);
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        if (playerController != null)
            playerController.canLook = true;
        
        Debug.Log("[CharacterUI] Closed");
    }
    
    void RefreshSlots()
    {
        if (equipment == null) return;
        
        // Update each slot
        foreach (var kvp in slotUIs)
        {
            EquipSlot slot = kvp.Key;
            EquipSlotUI ui = kvp.Value;
            
            if (slot == EquipSlot.Weapon)
            {
                if (equipment.equippedWeapon != null)
                    ui.SetItem(equipment.equippedWeapon.weaponName, new Color(0.8f, 0.6f, 0.2f));
                else
                    ui.Clear();
            }
            else
            {
                ItemData item = equipment.GetEquipped(slot);
                if (item != null)
                    ui.SetItem(item.itemName, item.GetRarityColor());
                else
                    ui.Clear();
            }
        }
    }
    
    void CreatePanel()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[CharacterUI] No Canvas found!");
            return;
        }
        
        // Ensure EventSystem exists
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        
        // Main panel - left side of screen
        panel = new GameObject("CharacterPanel");
        panel.transform.SetParent(canvas.transform, false);
        
        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(250, 400);
        
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.1f, 0.15f, 0.95f);
        
        // Title
        CreateText(panel.transform, "Title", "CHARACTER", new Vector2(0, -15), 18, TextAnchor.MiddleCenter);
        CreateText(panel.transform, "Subtitle", "Press C to close", new Vector2(0, -35), 12, TextAnchor.MiddleCenter);
        
        // Equipment slots layout
        float slotSize = 60f;
        float centerX = 0f;
        
        // Head - top center
        CreateEquipSlot(EquipSlot.Helmet, "Head", new Vector2(centerX, 100), slotSize);
        
        // Chest - middle center  
        CreateEquipSlot(EquipSlot.Chest, "Chest", new Vector2(centerX, 30), slotSize);
        
        // Weapon - left of chest
        CreateEquipSlot(EquipSlot.Weapon, "Weapon", new Vector2(centerX - 70, 30), slotSize);
        
        // Shield - right of chest
        CreateEquipSlot(EquipSlot.Accessory1, "Shield", new Vector2(centerX + 70, 30), slotSize);
        
        // Legs - below chest
        CreateEquipSlot(EquipSlot.Legs, "Legs", new Vector2(centerX, -40), slotSize);
        
        // Shoes - bottom center
        CreateEquipSlot(EquipSlot.Accessory2, "Shoes", new Vector2(centerX, -110), slotSize);
        
        Debug.Log($"[CharacterUI] Created panel with {slotUIs.Count} slots");
    }
    
    void CreateEquipSlot(EquipSlot slotType, string label, Vector2 pos, float size)
    {
        GameObject slot = new GameObject($"Slot_{slotType}");
        slot.transform.SetParent(panel.transform, false);
        
        RectTransform rect = slot.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(size, size);
        
        Image bg = slot.AddComponent<Image>();
        bg.color = new Color(0.25f, 0.2f, 0.3f, 1f);
        
        // Slot label below
        CreateText(slot.transform, "Label", label, new Vector2(0, -size/2 - 10), 10, TextAnchor.MiddleCenter);
        
        // Icon area
        GameObject icon = new GameObject("Icon");
        icon.transform.SetParent(slot.transform, false);
        
        RectTransform iconRect = icon.AddComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(4, 4);
        iconRect.offsetMax = new Vector2(-4, -4);
        
        Image iconImg = icon.AddComponent<Image>();
        iconImg.color = Color.clear;
        
        // Item name text
        GameObject itemName = new GameObject("ItemName");
        itemName.transform.SetParent(slot.transform, false);
        
        RectTransform nameRect = itemName.AddComponent<RectTransform>();
        nameRect.anchorMin = Vector2.zero;
        nameRect.anchorMax = Vector2.one;
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;
        
        Text nameText = itemName.AddComponent<Text>();
        nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        nameText.fontSize = 9;
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.color = Color.white;
        
        // Button for unequipping
        Button btn = slot.AddComponent<Button>();
        EquipSlot capturedSlot = slotType;
        btn.onClick.AddListener(() => OnSlotClick(capturedSlot));
        
        // Store reference
        slotUIs[slotType] = new EquipSlotUI { iconImage = iconImg, nameText = nameText };
    }
    
    void CreateText(Transform parent, string name, string text, Vector2 pos, int fontSize, TextAnchor anchor)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(200, 20);
        
        Text t = obj.AddComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.alignment = anchor;
        t.color = Color.white;
    }
    
    void OnSlotClick(EquipSlot slot)
    {
        Debug.Log($"[CharacterUI] Clicked slot: {slot}");
        
        if (equipment == null) return;
        
        // Unequip item back to inventory
        if (slot == EquipSlot.Weapon && equipment.equippedWeapon != null)
        {
            Debug.Log($"[CharacterUI] Unequipping weapon: {equipment.equippedWeapon.weaponName}");
            equipment.EquipWeapon(null);
            RefreshSlots();
        }
        else
        {
            equipment.Unequip(slot);
            RefreshSlots();
        }
    }
    
    void OnDestroy()
    {
        if (equipment != null)
            equipment.OnEquipmentChanged -= OnEquipmentChanged;
        
        if (instance == this)
            instance = null;
    }
    
    class EquipSlotUI
    {
        public Image iconImage;
        public Text nameText;
        
        public void SetItem(string name, Color color)
        {
            iconImage.color = color;
            nameText.text = name.Length > 8 ? name.Substring(0, 8) : name;
        }
        
        public void Clear()
        {
            iconImage.color = Color.clear;
            nameText.text = "";
        }
    }
}
