using UnityEngine;
using System;

/// <summary>
/// Health management for player and enemies.
/// Handles damage, death, and optional regeneration.
/// </summary>
public class HealthSystem : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    
    [Header("Regeneration")]
    public bool canRegenerate = false;
    public float regenRate = 5f;             // HP per second
    public float regenDelay = 3f;            // Seconds after damage before regen starts
    
    [Header("Defense")]
    [Range(0f, 0.9f)]
    public float damageReduction = 0f;       // Percentage reduction (armor)
    public bool isInvulnerable = false;
    
    // Events for UI and game logic
    public event Action<float, float> OnHealthChanged;  // current, max
    public event Action OnDeath;
    public event Action<float> OnDamageTaken;           // damage amount
    
    private float lastDamageTime;
    private bool isDead = false;
    
    public bool IsDead => isDead;
    public float HealthPercent => currentHealth / maxHealth;
    
    void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
    
    void Update()
    {
        // Regeneration
        if (canRegenerate && !isDead && currentHealth < maxHealth)
        {
            if (Time.time - lastDamageTime >= regenDelay)
            {
                currentHealth = Mathf.Min(currentHealth + regenRate * Time.deltaTime, maxHealth);
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
            }
        }
    }
    
    /// <summary>
    /// Apply damage to this entity (interface implementation)
    /// </summary>
    public void TakeDamage(float damage)
    {
        TakeDamage(damage, DamageType.Physical);
    }
    
    /// <summary>
    /// Apply damage to this entity with damage type
    /// </summary>
    public void TakeDamage(float damage, DamageType type)
    {
        if (isDead || isInvulnerable) return;
        
        // Apply damage reduction
        float finalDamage = damage * (1f - damageReduction);
        
        currentHealth = Mathf.Max(0, currentHealth - finalDamage);
        lastDamageTime = Time.time;
        
        OnDamageTaken?.Invoke(finalDamage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        
        Debug.Log($"[Health] {gameObject.name} took {finalDamage:F1} damage. HP: {currentHealth:F0}/{maxHealth}");
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    /// <summary>
    /// Heal this entity
    /// </summary>
    public void Heal(float amount)
    {
        if (isDead) return;
        
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        
        Debug.Log($"[Health] {gameObject.name} healed {amount:F1}. HP: {currentHealth:F0}/{maxHealth}");
    }
    
    /// <summary>
    /// Set health to a specific value (for respawning, etc.)
    /// </summary>
    public void SetHealth(float amount)
    {
        currentHealth = Mathf.Clamp(amount, 0, maxHealth);
        isDead = currentHealth <= 0;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
    
    /// <summary>
    /// Full heal and reset death state
    /// </summary>
    public void Revive()
    {
        isDead = false;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        Debug.Log($"[Health] {gameObject.name} revived");
    }
    
    private void Die()
    {
        isDead = true;
        Debug.Log($"[Health] {gameObject.name} DIED");
        OnDeath?.Invoke();
    }
}
