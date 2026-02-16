using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using ThePale.Core;

/// <summary>
/// Villager AI that becomes hostile when attacked.
/// 
/// TWO MODES:
/// 1. Standalone: Wanders randomly on its own (useVillageSchedule = false)
/// 2. Village-managed: Defers to NPCSchedule/NPCMovement for daily routine,
///    but still handles animations and combat (useVillageSchedule = true)
/// 
/// In both modes, taking damage triggers hostile chase + attack behavior.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(HealthSystem))]
public class HostileVillagerAI : MonoBehaviour
{
    public enum State { Peaceful, Hostile, Attacking, Dead }
    
    [Header("Peaceful Behavior")]
    public float wanderRadius = 10f;
    public float minWaitTime = 2f;
    public float maxWaitTime = 6f;
    public float walkSpeed = 1.5f;
    
    [Header("Hostile Behavior")]
    public float chaseSpeed = 3.5f;
    public float attackRange = 2f;
    public float attackCooldown = 1.5f;
    public float attackDamage = 15f;
    public float attackWindup = 0.4f;
    
    [Header("Village Integration")]
    [Tooltip("When true, NPCSchedule drives peaceful movement. This AI only handles animations + combat.")]
    public bool useVillageSchedule = false;
    
    [Header("References")]
    public Animator animator;
    
    // State
    public State CurrentState { get; private set; } = State.Peaceful;
    
    // Components
    private NavMeshAgent agent;
    private HealthSystem health;
    private Transform player;
    private Collider villagerCollider;
    
    // Village components (cached if present)
    private NPCSchedule npcSchedule;
    private NPCMovement npcMovement;
    
    // Peaceful wandering (standalone mode only)
    private float waitTimer;
    private bool isWaiting = true;
    
    // Combat
    private float lastAttackTime = -999f;
    private bool isAttacking = false;
    
    // Animation hashes
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private static readonly int IsHostile = Animator.StringToHash("IsHostile");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int TakeHit = Animator.StringToHash("TakeHit");
    private static readonly int Die = Animator.StringToHash("Die");
    private static readonly int IsDead = Animator.StringToHash("IsDead");
    
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<HealthSystem>();
        villagerCollider = GetComponent<Collider>();
        
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        
        // Cache village components
        npcSchedule = GetComponent<NPCSchedule>();
        npcMovement = GetComponent<NPCMovement>();
        
        // Find player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
        
        // Setup agent
        agent.speed = walkSpeed;
        agent.angularSpeed = 120f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.5f;
        
        // Manual Y control — NavMesh height doesn't match terrain.
        // Agent still handles XZ pathfinding (including obstacle carving).
        agent.updatePosition = false;
        
        // Subscribe to health events
        if (health != null)
        {
            health.OnDamageTaken += OnDamageTaken;
            health.OnDeath += OnDeath;
        }
        
        // Snap to NavMesh
        SnapToNavMesh();
        
        // Start peaceful
        waitTimer = Random.Range(minWaitTime, maxWaitTime);
    }
    
    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamageTaken -= OnDamageTaken;
            health.OnDeath -= OnDeath;
        }
    }
    
    void Update()
    {
        if (CurrentState == State.Dead) return;
        
        switch (CurrentState)
        {
            case State.Peaceful:
                UpdatePeaceful();
                break;
            case State.Hostile:
                UpdateHostile();
                break;
            case State.Attacking:
                UpdateAttacking();
                break;
        }
        
        // Always drive walk animation from actual velocity,
        // regardless of who controls the NavMeshAgent
        UpdateWalkAnimation();
        
        // Sync position: agent handles XZ pathfinding (around carved walls),
        // we override Y from terrain so NPCs don't sink.
        SyncPosition();
    }
    
    void SyncPosition()
    {
        if (agent == null || !agent.enabled) return;
        
        Vector3 agentPos = agent.nextPosition;
        
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
            agentPos.y = terrain.SampleHeight(agentPos) + terrain.transform.position.y;
        
        transform.position = agentPos;
        agent.nextPosition = transform.position;
    }
    
    #region Animation
    
    /// <summary>
    /// Drive IsWalking from NavMeshAgent velocity. Works whether
    /// this AI, NPCMovement, or NPCSchedule is controlling movement.
    /// </summary>
    private void UpdateWalkAnimation()
    {
        if (animator == null || agent == null) return;
        if (CurrentState == State.Dead) return;
        
        bool moving = agent.velocity.magnitude > 0.15f;
        animator.SetBool(IsWalking, moving);
    }
    
    #endregion
    
    #region Peaceful Behavior
    
    void UpdatePeaceful()
    {
        // In village mode, check if the schedule is actually moving us.
        // If it is, let it drive. If not (no TimeSystem, idle phase, etc.),
        // fall through to wander so the NPC isn't frozen.
        if (useVillageSchedule)
        {
            bool villageIsMovingUs = npcMovement != null && npcMovement.IsMoving;
            if (villageIsMovingUs)
                return;
            // Otherwise fall through to wander as idle behavior
        }
        
        // Wander: pick random points, walk to them, wait, repeat
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                Vector3 destination = GetRandomNavMeshPoint();
                if (destination != Vector3.zero)
                {
                    agent.SetDestination(destination);
                    isWaiting = false;
                }
                else
                {
                    waitTimer = Random.Range(minWaitTime, maxWaitTime);
                }
            }
        }
        else
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                isWaiting = true;
                waitTimer = Random.Range(minWaitTime, maxWaitTime);
            }
        }
    }
    
    Vector3 GetRandomNavMeshPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * wanderRadius;
        randomDirection += transform.position;
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, wanderRadius, NavMesh.AllAreas))
        {
            return hit.position;
        }
        return Vector3.zero;
    }
    
    void SnapToNavMesh()
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 50f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            // NavMesh might not be baked yet — retry after a short delay
            StartCoroutine(RetrySnapToNavMesh());
        }
    }
    
    IEnumerator RetrySnapToNavMesh()
    {
        // Wait a frame for NavMesh to be fully available
        yield return null;
        yield return new WaitForSeconds(0.5f);
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 100f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            // Last resort: snap to terrain height
            RaycastHit terrainHit;
            Vector3 above = transform.position + Vector3.up * 50f;
            if (Physics.Raycast(above, Vector3.down, out terrainHit, 200f))
            {
                transform.position = terrainHit.point + Vector3.up * 0.1f;
                Debug.LogWarning($"[HostileVillagerAI] {name} snapped to terrain (no NavMesh found)");
            }
        }
    }
    
    #endregion
    
    #region Hostile Behavior
    
    void BecomeHostile()
    {
        if (CurrentState == State.Dead) return;
        
        Debug.Log($"[HostileVillagerAI] {gameObject.name} is now HOSTILE!");
        CurrentState = State.Hostile;
        
        // Take over the NavMeshAgent from village systems
        if (useVillageSchedule)
        {
            // Disable schedule and movement so they don't fight us
            if (npcSchedule != null) npcSchedule.enabled = false;
            if (npcMovement != null)
            {
                npcMovement.Stop();
                npcMovement.enabled = false;
            }
        }
        
        agent.speed = chaseSpeed;
        agent.stoppingDistance = attackRange * 0.8f;
        agent.isStopped = false;
        
        if (animator != null)
        {
            animator.SetBool(IsHostile, true);
        }
    }
    
    void UpdateHostile()
    {
        if (player == null) return;
        
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        
        // Chase player
        agent.SetDestination(player.position);
        
        // Check if in attack range
        if (distToPlayer <= attackRange)
        {
            CurrentState = State.Attacking;
            agent.isStopped = true;
        }
    }
    
    void UpdateAttacking()
    {
        if (player == null || isAttacking) return;
        
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        
        // Face player
        FaceTarget(player.position);
        
        // If player moved away, chase again
        if (distToPlayer > attackRange * 1.5f)
        {
            CurrentState = State.Hostile;
            agent.isStopped = false;
            return;
        }
        
        // Attack if ready
        if (Time.time - lastAttackTime >= attackCooldown)
        {
            StartCoroutine(PerformAttack());
        }
    }
    
    IEnumerator PerformAttack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;
        
        // Trigger attack animation
        if (animator != null)
        {
            animator.SetTrigger(Attack);
        }
        
        Debug.Log($"[HostileVillagerAI] {gameObject.name} attacking!");
        
        // Windup
        yield return new WaitForSeconds(attackWindup);
        
        // Check still in range and deal damage
        if (player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= attackRange * 1.3f)
            {
                HealthSystem playerHealth = player.GetComponent<HealthSystem>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(attackDamage);
                    Debug.Log($"[HostileVillagerAI] Hit player for {attackDamage} damage!");
                }
            }
        }
        
        // Wait for attack animation to finish
        yield return new WaitForSeconds(0.5f);
        
        isAttacking = false;
    }
    
    void FaceTarget(Vector3 target)
    {
        Vector3 direction = (target - transform.position);
        direction.y = 0;
        
        if (direction.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
        }
    }
    
    #endregion
    
    #region Events
    
    void OnDamageTaken(float damage)
    {
        if (CurrentState == State.Dead) return;
        
        // Play hit reaction
        if (animator != null)
        {
            animator.SetTrigger(TakeHit);
        }
        
        // Become hostile if peaceful
        if (CurrentState == State.Peaceful)
        {
            BecomeHostile();
        }
    }
    
    void OnDeath()
    {
        Debug.Log($"[HostileVillagerAI] {gameObject.name} died!");
        CurrentState = State.Dead;
        
        // Stop movement
        agent.isStopped = true;
        agent.enabled = false;
        
        // Disable village systems
        if (npcSchedule != null) npcSchedule.enabled = false;
        if (npcMovement != null) npcMovement.enabled = false;
        
        // Disable main collider so player can walk through
        if (villagerCollider != null)
        {
            villagerCollider.enabled = false;
        }
        
        // Play death animation then ragdoll
        StartCoroutine(DeathSequence());
    }
    
    IEnumerator DeathSequence()
    {
        Debug.Log($"[HostileVillagerAI] {gameObject.name} starting death sequence");
        
        if (animator != null)
        {
            // Trigger death animation
            animator.SetTrigger(Die);
            animator.SetBool(IsDead, true);
            
            // Wait for animator to transition into death state
            yield return new WaitForSeconds(0.1f);
            
            // Wait for death state to start
            float timeout = 3f;
            float elapsed = 0f;
            bool inDeathState = false;
            
            while (elapsed < timeout)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                
                if (stateInfo.normalizedTime < 0.5f && !inDeathState)
                {
                    inDeathState = true;
                    Debug.Log($"[HostileVillagerAI] Death animation started");
                }
                
                if (inDeathState && stateInfo.normalizedTime >= 0.9f)
                {
                    Debug.Log($"[HostileVillagerAI] Death animation complete");
                    break;
                }
                
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        
        // Small pause then ragdoll
        yield return new WaitForSeconds(0.2f);
        
        EnableRagdoll();
        enabled = false;
    }
    
    void EnableRagdoll()
    {
        // Disable animator so ragdoll physics takes over
        if (animator != null)
        {
            animator.enabled = false;
        }
        
        // Find ragdoll rigidbodies
        Rigidbody[] ragdollBodies = GetComponentsInChildren<Rigidbody>();
        Collider[] ragdollColliders = GetComponentsInChildren<Collider>();
        
        int ragdollCount = 0;
        foreach (Rigidbody rb in ragdollBodies)
        {
            if (rb.gameObject != gameObject)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                ragdollCount++;
            }
        }
        
        foreach (Collider col in ragdollColliders)
        {
            if (col.gameObject != gameObject)
            {
                col.enabled = true;
            }
        }
        
        if (ragdollCount > 0)
        {
            Debug.Log($"[HostileVillagerAI] {gameObject.name} ragdoll enabled ({ragdollCount} bodies)");
        }
        else
        {
            Debug.Log($"[HostileVillagerAI] {gameObject.name} no ragdoll found, doing simple fall");
            StartCoroutine(SimpleFall());
        }
    }
    
    IEnumerator SimpleFall()
    {
        float fallTime = 0.5f;
        float elapsed = 0f;
        Quaternion startRot = transform.rotation;
        
        float fallDirection = Random.value > 0.5f ? 1f : -1f;
        Quaternion endRot = startRot * Quaternion.Euler(90f * fallDirection, 0f, 0f);
        
        while (elapsed < fallTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fallTime;
            t = t * t;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }
        
        transform.rotation = endRot;
    }
    
    #endregion
    
    void OnDrawGizmosSelected()
    {
        // Attack range
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // Wander radius
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, wanderRadius);
    }
}
