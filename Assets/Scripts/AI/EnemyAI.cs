using UnityEngine;

/// <summary>
/// Basic enemy AI with state machine.
/// States: Idle, Patrol, Chase, Attack
/// </summary>
public class EnemyAI : MonoBehaviour
{
    public enum State { Idle, Patrol, Chase, Attack }
    
    [Header("Detection")]
    public float detectionRange = 10f;
    public float attackRange = 2f;
    public float fieldOfView = 120f;
    public LayerMask obstacleMask;
    
    [Header("Movement")]
    public float walkSpeed = 2f;
    public float chaseSpeed = 4f;
    public float rotationSpeed = 5f;
    
    [Header("Patrol")]
    public Transform[] patrolPoints;
    public float patrolWaitTime = 2f;
    public float wanderRadius = 5f;
    
    [Header("Combat")]
    public float attackDamage = 10f;
    public float attackCooldown = 1.5f;
    public float attackWindup = 0.3f;
    
    [Header("Debug")]
    public bool showDebug = true;
    
    // State
    public State CurrentState { get; private set; } = State.Idle;
    
    // References
    private Transform player;
    private CharacterController controller;
    private HealthSystem health;
    private Vector3 startPosition;
    
    // Patrol
    private int currentPatrolIndex = 0;
    private float patrolWaitTimer = 0f;
    private Vector3 wanderTarget;
    
    // Combat
    private float lastAttackTime = -999f;
    private bool isAttacking = false;
    
    // Chase
    private Vector3 lastKnownPlayerPos;
    private float lostPlayerTimer = 0f;
    private float lostPlayerTimeout = 3f;
    
    void Start()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<HealthSystem>();
        startPosition = transform.position;
        
        // Find player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        
        // Add CharacterController if missing
        if (controller == null)
        {
            controller = gameObject.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = Vector3.zero;  // Capsule primitive is already centered
        }
        
        // Subscribe to death
        if (health != null)
        {
            health.OnDeath += OnDeath;
        }
        
        // Initialize wander target
        wanderTarget = GetRandomWanderPoint();
        
        Debug.Log($"[EnemyAI] {gameObject.name} initialized. State: {CurrentState}");
    }
    
    void Update()
    {
        if (health != null && health.IsDead) return;
        if (player == null) return;
        
        // Update state machine
        switch (CurrentState)
        {
            case State.Idle:
                UpdateIdle();
                break;
            case State.Patrol:
                UpdatePatrol();
                break;
            case State.Chase:
                UpdateChase();
                break;
            case State.Attack:
                UpdateAttack();
                break;
        }
        
        // Apply gravity
        if (controller != null && !controller.isGrounded)
        {
            controller.Move(Vector3.down * 9.8f * Time.deltaTime);
        }
    }
    
    void UpdateIdle()
    {
        // Check for player detection
        if (CanSeePlayer())
        {
            ChangeState(State.Chase);
            return;
        }
        
        // Transition to patrol after a moment
        patrolWaitTimer += Time.deltaTime;
        if (patrolWaitTimer >= patrolWaitTime)
        {
            ChangeState(State.Patrol);
        }
    }
    
    void UpdatePatrol()
    {
        // Check for player detection
        if (CanSeePlayer())
        {
            ChangeState(State.Chase);
            return;
        }
        
        // Move toward patrol target
        Vector3 target = GetPatrolTarget();
        Vector3 direction = (target - transform.position);
        direction.y = 0;
        
        if (direction.magnitude < 1f)
        {
            // Reached patrol point
            patrolWaitTimer += Time.deltaTime;
            if (patrolWaitTimer >= patrolWaitTime)
            {
                NextPatrolPoint();
                patrolWaitTimer = 0f;
            }
        }
        else
        {
            // Move toward target
            MoveToward(target, walkSpeed);
        }
    }
    
    void UpdateChase()
    {
        // Check if player in attack range
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        
        if (distToPlayer <= attackRange)
        {
            ChangeState(State.Attack);
            return;
        }
        
        // Check if we can still see player
        if (CanSeePlayer())
        {
            lastKnownPlayerPos = player.position;
            lostPlayerTimer = 0f;
            MoveToward(player.position, chaseSpeed);
        }
        else
        {
            // Lost sight, move to last known position
            lostPlayerTimer += Time.deltaTime;
            
            if (lostPlayerTimer >= lostPlayerTimeout)
            {
                // Give up chase
                ChangeState(State.Patrol);
                return;
            }
            
            // Move to last known position
            float distToLastKnown = Vector3.Distance(transform.position, lastKnownPlayerPos);
            if (distToLastKnown > 1f)
            {
                MoveToward(lastKnownPlayerPos, chaseSpeed);
            }
            else
            {
                // Reached last known position, look around
                ChangeState(State.Idle);
            }
        }
    }
    
    void UpdateAttack()
    {
        if (isAttacking) return;
        
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        
        // Face the player
        FaceTarget(player.position);
        
        // Check if player moved out of range
        if (distToPlayer > attackRange * 1.5f)
        {
            ChangeState(State.Chase);
            return;
        }
        
        // Attack if cooldown is ready
        if (Time.time - lastAttackTime >= attackCooldown)
        {
            StartCoroutine(PerformAttack());
        }
    }
    
    System.Collections.IEnumerator PerformAttack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;
        
        Debug.Log($"[EnemyAI] {gameObject.name} attacking!");
        
        // Windup
        yield return new WaitForSeconds(attackWindup);
        
        // Check if still in range
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        if (distToPlayer <= attackRange * 1.2f)
        {
            // Deal damage
            HealthSystem playerHealth = player.GetComponent<HealthSystem>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage);
                Debug.Log($"[EnemyAI] Hit player for {attackDamage} damage!");
            }
        }
        else
        {
            Debug.Log($"[EnemyAI] Attack missed - player moved away");
        }
        
        isAttacking = false;
    }
    
    bool CanSeePlayer()
    {
        if (player == null) return false;
        
        Vector3 dirToPlayer = player.position - transform.position;
        float distToPlayer = dirToPlayer.magnitude;
        
        // Range check
        if (distToPlayer > detectionRange) return false;
        
        // FOV check
        dirToPlayer.y = 0;
        float angle = Vector3.Angle(transform.forward, dirToPlayer);
        if (angle > fieldOfView / 2f) return false;
        
        // Line of sight check
        Vector3 eyePos = transform.position + Vector3.up * 1.5f;
        Vector3 playerCenter = player.position + Vector3.up * 1f;
        
        if (Physics.Raycast(eyePos, (playerCenter - eyePos).normalized, out RaycastHit hit, distToPlayer, obstacleMask))
        {
            // Something is blocking view
            if (!hit.transform.CompareTag("Player"))
            {
                return false;
            }
        }
        
        return true;
    }
    
    void MoveToward(Vector3 target, float speed)
    {
        Vector3 direction = (target - transform.position);
        direction.y = 0;
        direction.Normalize();
        
        // Rotate toward target
        FaceTarget(target);
        
        // Move
        if (controller != null)
        {
            controller.Move(direction * speed * Time.deltaTime);
        }
        else
        {
            transform.position += direction * speed * Time.deltaTime;
        }
    }
    
    void FaceTarget(Vector3 target)
    {
        Vector3 direction = (target - transform.position);
        direction.y = 0;
        
        if (direction.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
    
    Vector3 GetPatrolTarget()
    {
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            return patrolPoints[currentPatrolIndex].position;
        }
        return wanderTarget;
    }
    
    void NextPatrolPoint()
    {
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        }
        else
        {
            wanderTarget = GetRandomWanderPoint();
        }
    }
    
    Vector3 GetRandomWanderPoint()
    {
        Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;
        Vector3 point = startPosition + new Vector3(randomCircle.x, 0, randomCircle.y);
        return point;
    }
    
    void ChangeState(State newState)
    {
        if (CurrentState == newState) return;
        
        Debug.Log($"[EnemyAI] {gameObject.name}: {CurrentState} -> {newState}");
        CurrentState = newState;
        
        // Reset state-specific timers
        patrolWaitTimer = 0f;
        lostPlayerTimer = 0f;
    }
    
    void OnDeath()
    {
        Debug.Log($"[EnemyAI] {gameObject.name} died!");
        enabled = false;
        
        // Could add death animation, ragdoll, etc.
        // For now, just disable after a delay
        Destroy(gameObject, 3f);
    }
    
    void OnDrawGizmosSelected()
    {
        if (!showDebug) return;
        
        // Detection range
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // Attack range
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        // FOV
        Gizmos.color = Color.yellow;
        Vector3 leftDir = Quaternion.Euler(0, -fieldOfView / 2f, 0) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0, fieldOfView / 2f, 0) * transform.forward;
        Gizmos.DrawRay(transform.position + Vector3.up, leftDir * detectionRange);
        Gizmos.DrawRay(transform.position + Vector3.up, rightDir * detectionRange);
        
        // Wander radius
        if (Application.isPlaying && patrolPoints == null || patrolPoints?.Length == 0)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
            Gizmos.DrawWireSphere(startPosition, wanderRadius);
        }
    }
}
