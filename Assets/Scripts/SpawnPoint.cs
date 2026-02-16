using UnityEngine;

/// <summary>
/// Marks a spawn point in the scene.
/// Can spawn a prefab on start or be used by other systems.
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    public enum SpawnType { Player, Villager, Enemy }
    
    [Header("Settings")]
    public SpawnType spawnType = SpawnType.Villager;
    public GameObject prefabToSpawn;
    public bool spawnOnStart = true;
    
    [Header("Gizmo")]
    public float gizmoRadius = 0.5f;
    
    private void Start()
    {
        if (spawnOnStart && prefabToSpawn != null)
        {
            Spawn();
        }
    }
    
    public GameObject Spawn()
    {
        if (prefabToSpawn == null)
        {
            Debug.LogWarning($"SpawnPoint {name}: No prefab assigned!");
            return null;
        }
        
        GameObject spawned = Instantiate(prefabToSpawn, transform.position, transform.rotation);
        Debug.Log($"Spawned {prefabToSpawn.name} at {transform.position}");
        return spawned;
    }
    
    private void OnDrawGizmos()
    {
        // Color based on type
        switch (spawnType)
        {
            case SpawnType.Player:
                Gizmos.color = Color.green;
                break;
            case SpawnType.Villager:
                Gizmos.color = Color.blue;
                break;
            case SpawnType.Enemy:
                Gizmos.color = Color.red;
                break;
        }
        
        Gizmos.DrawWireSphere(transform.position, gizmoRadius);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * gizmoRadius * 2);
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.position, gizmoRadius * 0.3f);
    }
}
