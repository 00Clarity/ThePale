using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor tools for testing the inventory system.
/// </summary>
public static class InventorySetup
{
    [MenuItem("Tools/THE PALE/Create Test Items")]
    public static void CreateTestItems()
    {
        // Create items folder if needed
        if (!AssetDatabase.IsValidFolder("Assets/Data"))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }
        if (!AssetDatabase.IsValidFolder("Assets/Data/Items"))
        {
            AssetDatabase.CreateFolder("Assets/Data", "Items");
        }
        
        // Health Potion
        ConsumableData healthPotion = ScriptableObject.CreateInstance<ConsumableData>();
        healthPotion.itemName = "Health Potion";
        healthPotion.description = "Restores 30 health.";
        healthPotion.healthRestore = 30f;
        healthPotion.rarity = ItemRarity.Common;
        healthPotion.baseValue = 25;
        AssetDatabase.CreateAsset(healthPotion, "Assets/Data/Items/HealthPotion.asset");
        
        // Greater Health Potion
        ConsumableData greaterHealthPotion = ScriptableObject.CreateInstance<ConsumableData>();
        greaterHealthPotion.itemName = "Greater Health Potion";
        greaterHealthPotion.description = "Restores 75 health.";
        greaterHealthPotion.healthRestore = 75f;
        greaterHealthPotion.rarity = ItemRarity.Uncommon;
        greaterHealthPotion.baseValue = 75;
        AssetDatabase.CreateAsset(greaterHealthPotion, "Assets/Data/Items/GreaterHealthPotion.asset");
        
        // Stamina Potion
        ConsumableData staminaPotion = ScriptableObject.CreateInstance<ConsumableData>();
        staminaPotion.itemName = "Stamina Potion";
        staminaPotion.description = "Restores 50 stamina.";
        staminaPotion.staminaRestore = 50f;
        staminaPotion.rarity = ItemRarity.Common;
        staminaPotion.baseValue = 20;
        AssetDatabase.CreateAsset(staminaPotion, "Assets/Data/Items/StaminaPotion.asset");
        
        // Basic Sword
        WeaponData basicSword = ScriptableObject.CreateInstance<WeaponData>();
        basicSword.weaponName = "Rusty Sword";
        basicSword.baseDamage = 15f;
        basicSword.attackRange = 2f;
        basicSword.attackAngle = 70f;
        basicSword.staminaCost = 12f;
        basicSword.windupTime = 0.15f;
        basicSword.recoveryTime = 0.25f;
        basicSword.type = WeaponType.OneHanded;
        AssetDatabase.CreateAsset(basicSword, "Assets/Data/Items/RustySword.asset");
        
        // Good Sword
        WeaponData goodSword = ScriptableObject.CreateInstance<WeaponData>();
        goodSword.weaponName = "Iron Longsword";
        goodSword.baseDamage = 25f;
        goodSword.attackRange = 2.5f;
        goodSword.attackAngle = 80f;
        goodSword.staminaCost = 18f;
        goodSword.critChance = 0.15f;
        goodSword.critMultiplier = 1.75f;
        goodSword.windupTime = 0.2f;
        goodSword.recoveryTime = 0.3f;
        goodSword.type = WeaponType.TwoHanded;
        AssetDatabase.CreateAsset(goodSword, "Assets/Data/Items/IronLongsword.asset");
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("[InventorySetup] ✓ Created test items in Assets/Data/Items/");
    }
    
    [MenuItem("Tools/THE PALE/Spawn Test Pickups")]
    public static void SpawnTestPickups()
    {
        // Find player position
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        Vector3 spawnPos = player != null ? player.transform.position : Vector3.zero;
        
        // Load test items
        ConsumableData healthPotion = AssetDatabase.LoadAssetAtPath<ConsumableData>("Assets/Data/Items/HealthPotion.asset");
        WeaponData sword = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Data/Items/RustySword.asset");
        
        if (healthPotion == null || sword == null)
        {
            Debug.LogError("[InventorySetup] Test items not found! Run 'Create Test Items' first.");
            return;
        }
        
        // Spawn pickups around player
        CreatePickupObject(healthPotion, spawnPos + new Vector3(2, 0.5f, 2), 3);
        CreatePickupObject(healthPotion, spawnPos + new Vector3(-2, 0.5f, 3), 1);
        
        // Spawn sword (can't use ItemPickup directly since WeaponData isn't ItemData)
        // For now, just spawn a placeholder
        GameObject swordPickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
        swordPickup.name = "Pickup_RustySword";
        swordPickup.transform.position = spawnPos + new Vector3(0, 0.5f, 4);
        swordPickup.transform.localScale = Vector3.one * 0.4f;
        
        Renderer renderer = swordPickup.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.6f, 0.5f, 0.3f);  // Brown/rusty color
        renderer.material = mat;
        
        // Add a custom pickup script for weapons (simplified for now)
        WeaponPickup weaponPickup = swordPickup.AddComponent<WeaponPickup>();
        weaponPickup.weapon = sword;
        
        Debug.Log("[InventorySetup] ✓ Spawned test pickups near player");
    }
    
    static void CreatePickupObject(ItemData item, Vector3 position, int amount)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"Pickup_{item.itemName}";
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.3f;
        
        Renderer renderer = go.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = item.GetRarityColor();
        renderer.material = mat;
        
        ItemPickup pickup = go.AddComponent<ItemPickup>();
        pickup.item = item;
        pickup.amount = amount;
    }
}
