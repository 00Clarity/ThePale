using UnityEngine;

/// <summary>
/// Pickup for weapons (separate from ItemPickup since WeaponData isn't ItemData).
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    [Header("Weapon")]
    public WeaponData weapon;
    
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
        
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
        
        if (weapon != null)
            gameObject.name = $"Pickup_{weapon.weaponName}";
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
            
            if (canPickup && Input.GetKeyDown(pickupKey))
            {
                TryPickup();
            }
        }
    }
    
    void TryPickup()
    {
        if (weapon == null)
        {
            Debug.LogWarning("[WeaponPickup] No weapon assigned!");
            return;
        }
        
        // Get player equipment manager
        EquipmentManager equipment = player.GetComponent<EquipmentManager>();
        if (equipment != null)
        {
            // Equip the weapon
            equipment.EquipWeapon(weapon);
            Debug.Log($"[WeaponPickup] Equipped {weapon.weaponName}");
            Destroy(gameObject);
        }
        else
        {
            Debug.LogWarning("[WeaponPickup] Player has no EquipmentManager!");
        }
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, pickupRange);
    }
}
