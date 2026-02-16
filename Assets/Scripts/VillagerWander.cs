using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Simple wandering behavior for Dunmer villager.
/// Picks random points and walks to them, plays idle animations between walks.
/// </summary>
public class VillagerWander : MonoBehaviour
{
    [Header("Movement")]
    public float wanderRadius = 10f;
    public float minWaitTime = 2f;
    public float maxWaitTime = 6f;
    public float walkSpeed = 1.5f;
    
    [Header("Animation")]
    public Animator animator;
    
    private NavMeshAgent agent;
    private float waitTimer;
    private bool isWaiting = true;
    
    // Animation parameter hashes
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private static readonly int IdleType = Animator.StringToHash("IdleType");
    
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = gameObject.AddComponent<NavMeshAgent>();
        }
        
        agent.speed = walkSpeed;
        agent.angularSpeed = 120f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.5f;
        
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
        
        // Snap to NavMesh on start
        SnapToNavMesh();
        
        // Start with a wait
        waitTimer = Random.Range(minWaitTime, maxWaitTime);
        SetRandomIdleAnimation();
    }
    
    void SnapToNavMesh()
    {
        NavMeshHit hit;
        // Search up to 500 units below/around current position for NavMesh
        if (NavMesh.SamplePosition(transform.position, out hit, 500f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            Debug.Log($"Villager snapped to NavMesh at {hit.position}");
        }
        else
        {
            Debug.LogWarning("Could not find NavMesh near villager!");
        }
    }
    
    void Update()
    {
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                // Pick new destination and start walking
                Vector3 destination = GetRandomNavMeshPoint();
                if (destination != Vector3.zero)
                {
                    agent.SetDestination(destination);
                    isWaiting = false;
                    
                    if (animator != null)
                    {
                        animator.SetBool(IsWalking, true);
                    }
                }
                else
                {
                    // Couldn't find valid point, wait again
                    waitTimer = Random.Range(minWaitTime, maxWaitTime);
                }
            }
        }
        else
        {
            // Check if reached destination
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                // Arrived, start waiting
                isWaiting = true;
                waitTimer = Random.Range(minWaitTime, maxWaitTime);
                
                if (animator != null)
                {
                    animator.SetBool(IsWalking, false);
                    SetRandomIdleAnimation();
                }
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
    
    void SetRandomIdleAnimation()
    {
        if (animator != null)
        {
            // Cycle through idle types: 0=Breathing, 1=Happy, 2=Ready
            animator.SetInteger(IdleType, Random.Range(0, 3));
        }
    }
}
