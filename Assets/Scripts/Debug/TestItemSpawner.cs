using UnityEngine;

/// <summary>
/// Spawns test items at game start for testing inventory.
/// Attach to any object or it auto-runs.
/// </summary>
public class TestItemSpawner : MonoBehaviour
{
    public static bool hasSpawned = false;
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoSpawn()
    {
        if (hasSpawned) return;
        hasSpawned = true;
        
        // Find player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            Debug.Log("[TestItemSpawner] No player found, skipping item spawn");
            return;
        }
        
        // Add InventoryUI if not exists
        if (Object.FindFirstObjectByType<InventoryUI>() == null)
        {
            GameObject invUI = new GameObject("InventoryUI");
            invUI.AddComponent<InventoryUI>();
            Debug.Log("[TestItemSpawner] Created InventoryUI");
        }
        
        // Add CharacterUI if not exists
        if (Object.FindFirstObjectByType<CharacterUI>() == null)
        {
            GameObject charUI = new GameObject("CharacterUI");
            charUI.AddComponent<CharacterUI>();
            Debug.Log("[TestItemSpawner] Created CharacterUI");
        }
        
        Vector3 playerPos = playerObj.transform.position;
        
        // Load items from Resources or find them
        ConsumableData healthPotion = Resources.Load<ConsumableData>("Items/HealthPotion");
        ConsumableData staminaPotion = Resources.Load<ConsumableData>("Items/StaminaPotion");
        WeaponData rustySword = Resources.Load<WeaponData>("Items/RustySword");
        
        // If Resources.Load failed, try to find them another way
        if (healthPotion == null)
        {
            // Create runtime test items
            Debug.Log("[TestItemSpawner] Creating runtime test items...");
            SpawnTestPickups(playerPos);
        }
        else
        {
            Debug.Log("[TestItemSpawner] Loaded items from Resources");
            // Spawn with loaded assets
        }
    }
    
    static void SpawnTestPickups(Vector3 playerPos)
    {
        // Health Potion pickup (green cube)
        CreateSimplePickup("HealthPotion", playerPos + new Vector3(3, 0.5f, 2), 
            new Color(0.8f, 0.2f, 0.2f), PickupType.Health, 30f, 2);
        
        // Stamina Potion pickup (blue cube)  
        CreateSimplePickup("StaminaPotion", playerPos + new Vector3(-3, 0.5f, 2),
            new Color(0.2f, 0.4f, 0.8f), PickupType.Stamina, 50f, 2);
        
        // Sword pickup (brown/gold cube)
        CreateWeaponPickup("RustySword", playerPos + new Vector3(0, 0.5f, 5),
            new Color(0.7f, 0.5f, 0.2f), 20f);
        
        Debug.Log("[TestItemSpawner] ✓ Spawned test pickups near player");
    }
    
    static void CreateSimplePickup(string name, Vector3 pos, Color color, PickupType type, float amount, int count)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"Pickup_{name}";
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.35f;
        
        // Color
        Renderer renderer = go.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Metallic", 0.3f);
        mat.SetFloat("_Glossiness", 0.7f);
        renderer.material = mat;
        
        // Add simple pickup behavior
        SimplePickup pickup = go.AddComponent<SimplePickup>();
        pickup.pickupType = type;
        pickup.amount = amount;
        pickup.count = count;
        pickup.displayName = name;
    }
    
    static void CreateWeaponPickup(string name, Vector3 pos, Color color, float damage)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"Pickup_{name}";
        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.2f, 0.6f, 0.2f);  // Sword-ish shape
        
        // Color
        Renderer renderer = go.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Metallic", 0.6f);
        mat.SetFloat("_Glossiness", 0.8f);
        renderer.material = mat;
        
        // Add weapon pickup
        SimpleWeaponPickup pickup = go.AddComponent<SimpleWeaponPickup>();
        pickup.weaponName = name;
        pickup.damage = damage;
    }
}

public enum PickupType { Health, Stamina }

/// <summary>
/// Simple runtime pickup (doesn't need ScriptableObject assets)
/// </summary>
public class SimplePickup : MonoBehaviour
{
    public PickupType pickupType;
    public float amount;
    public int count = 1;
    public string displayName;
    public float pickupRange = 2f;
    
    private Transform player;
    private Vector3 startPos;
    
    void Start()
    {
        startPos = transform.position;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }
    
    void Update()
    {
        // Bob and rotate
        float bob = Mathf.Sin(Time.time * 2f) * 0.15f;
        transform.position = startPos + Vector3.up * bob;
        transform.Rotate(Vector3.up, 60f * Time.deltaTime);
        
        // Check pickup
        if (player != null && Input.GetKeyDown(KeyCode.E))
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= pickupRange)
            {
                TryPickup();
            }
        }
    }
    
    void TryPickup()
    {
        // Get player inventory
        Inventory inventory = player.GetComponent<Inventory>();
        if (inventory == null)
        {
            Debug.LogWarning("[Pickup] Player has no Inventory!");
            return;
        }
        
        // Create a runtime ConsumableData
        ConsumableData item = ScriptableObject.CreateInstance<ConsumableData>();
        item.itemName = displayName;
        item.isStackable = true;
        item.maxStackSize = 20;
        
        if (pickupType == PickupType.Health)
        {
            item.healthRestore = amount;
            item.description = $"Restores {amount} health.";
            item.rarity = ItemRarity.Uncommon;  // Green color
        }
        else if (pickupType == PickupType.Stamina)
        {
            item.staminaRestore = amount;
            item.description = $"Restores {amount} stamina.";
            item.rarity = ItemRarity.Rare;  // Blue color
        }
        
        // Add to inventory
        if (inventory.AddItem(item, count))
        {
            Debug.Log($"[Pickup] Added {count}x {displayName} to inventory");
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("[Pickup] Inventory full!");
        }
    }
}

/// <summary>
/// Simple weapon pickup (creates weapon stats at runtime)
/// </summary>
public class SimpleWeaponPickup : MonoBehaviour
{
    public string weaponName;
    public float damage = 15f;
    public float pickupRange = 2f;
    
    private Transform player;
    private Vector3 startPos;
    
    void Start()
    {
        startPos = transform.position;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }
    
    void Update()
    {
        // Bob and rotate
        float bob = Mathf.Sin(Time.time * 2f) * 0.15f;
        transform.position = startPos + Vector3.up * bob;
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
        
        // Check pickup
        if (player != null && Input.GetKeyDown(KeyCode.E))
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= pickupRange)
            {
                TryPickup();
            }
        }
    }
    
    void TryPickup()
    {
        // Get player inventory
        Inventory inventory = player.GetComponent<Inventory>();
        if (inventory == null)
        {
            Debug.LogWarning("[WeaponPickup] Player has no Inventory!");
            return;
        }
        
        // Create a weapon item for inventory
        WeaponItem weaponItem = ScriptableObject.CreateInstance<WeaponItem>();
        weaponItem.itemName = weaponName;
        weaponItem.itemType = ItemType.Weapon;
        weaponItem.equipSlot = EquipmentSlot.Weapon;
        weaponItem.isStackable = false;
        weaponItem.rarity = ItemRarity.Uncommon;
        weaponItem.baseDamage = damage;
        weaponItem.attackRange = 2.5f;
        weaponItem.attackAngle = 80f;
        weaponItem.staminaCost = 12f;
        
        // Add to inventory
        if (inventory.AddItem(weaponItem, 1))
        {
            Debug.Log($"[Pickup] Added {weaponName} to inventory");
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("[Pickup] Inventory full!");
        }
    }
}
