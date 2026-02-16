using UnityEngine;

/// <summary>
/// Attach to objects in the world that can be picked up.
/// Player presses E (or interact key) when in range.
/// </summary>
public class ItemPickup : MonoBehaviour
{
    [Header("Item")]
    public ItemData item;
    public int amount = 1;
    
    [Header("Interaction")]
    public float pickupRange = 2f;
    public KeyCode pickupKey = KeyCode.E;
    
    [Header("Visual")]
    public bool bobUpDown = true;
    public float bobSpeed = 2f;
    public float bobHeight = 0.2f;
    public bool rotate = true;
    public float rotateSpeed = 90f;
    
    private Vector3 startPos;
    private Transform player;
    private bool canPickup = false;
    
    void Start()
    {
        startPos = transform.position;
        
        // Find player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
        
        // Set name for debugging
        if (item != null)
            gameObject.name = $"Pickup_{item.itemName}";
    }
    
    void Update()
    {
        // Visual effects
        if (bobUpDown)
        {
            float newY = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }
        
        if (rotate)
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
        }
        
        // Check distance to player
        if (player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            canPickup = dist <= pickupRange;
            
            // Pickup input
            if (canPickup && Input.GetKeyDown(pickupKey))
            {
                TryPickup();
            }
        }
    }
    
    void TryPickup()
    {
        if (item == null)
        {
            Debug.LogWarning("[Pickup] No item assigned!");
            return;
        }
        
        // Get player inventory
        Inventory inventory = player.GetComponent<Inventory>();
        if (inventory == null)
        {
            Debug.LogWarning("[Pickup] Player has no Inventory component!");
            return;
        }
        
        // Try to add to inventory
        if (inventory.AddItem(item, amount))
        {
            Debug.Log($"[Pickup] Picked up {amount}x {item.itemName}");
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("[Pickup] Inventory full!");
        }
    }
    
    void OnDrawGizmosSelected()
    {
        // Show pickup range
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, pickupRange);
    }
    
    /// <summary>
    /// Create a pickup from an item at a position
    /// </summary>
    public static ItemPickup CreatePickup(ItemData item, Vector3 position, int amount = 1)
    {
        GameObject go;
        
        // Use world prefab if available
        if (item.worldPrefab != null)
        {
            go = Instantiate(item.worldPrefab, position, Quaternion.identity);
        }
        else
        {
            // Create simple cube placeholder
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.3f;
            
            // Color based on rarity
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = item.GetRarityColor();
                renderer.material = mat;
            }
        }
        
        ItemPickup pickup = go.AddComponent<ItemPickup>();
        pickup.item = item;
        pickup.amount = amount;
        
        return pickup;
    }
}
