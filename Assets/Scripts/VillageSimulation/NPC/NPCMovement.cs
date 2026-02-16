using System;
using UnityEngine;
using UnityEngine.AI;

namespace ThePale.Core
{
    /// <summary>
    /// Handles NPC movement between locations.
    /// 
    /// Supports two modes:
    /// 1. Simple mode: Direct movement toward target (no obstacles)
    /// 2. NavMesh mode: Uses Unity NavMesh for pathfinding (if NavMeshAgent present)
    /// 
    /// SETUP:
    /// - For simple movement: Just add this component
    /// - For NavMesh: Add NavMeshAgent component, bake NavMesh in scene
    /// </summary>
    public class NPCMovement : MonoBehaviour
    {
        // ============================================
        // SETTINGS (Editable in Inspector)
        // ============================================

        [Header("Movement Settings")]
        [Tooltip("Walking speed in units per second")]
        public float walkSpeed = 3f;

        [Tooltip("Running speed (for fleeing, urgent needs)")]
        public float runSpeed = 6f;

        [Tooltip("How close to destination before considered 'arrived'")]
        public float arrivalDistance = 0.5f;

        [Tooltip("Should NPC rotate to face movement direction?")]
        public bool rotateTowardMovement = true;

        [Tooltip("Rotation speed in degrees per second")]
        public float rotationSpeed = 360f;

        [Header("Current State (Read Only)")]
        [SerializeField] private bool _isMoving;
        [SerializeField] private Vector3 _currentDestination;
        [SerializeField] private bool _isRunning;

        // ============================================
        // PRIVATE
        // ============================================

        private NavMeshAgent navAgent;
        private Action onArrivalCallback;
        private bool useNavMesh;

        // ============================================
        // PUBLIC PROPERTIES
        // ============================================

        public bool IsMoving => _isMoving;
        public Vector3 CurrentDestination => _currentDestination;
        public bool IsRunning => _isRunning;

        /// <summary>
        /// Current movement speed (walk or run)
        /// </summary>
        public float CurrentSpeed => _isRunning ? runSpeed : walkSpeed;

        // ============================================
        // UNITY LIFECYCLE
        // ============================================

        void Awake()
        {
            navAgent = GetComponent<NavMeshAgent>();
            useNavMesh = navAgent != null;

            if (useNavMesh)
            {
                navAgent.speed = walkSpeed;
                navAgent.stoppingDistance = arrivalDistance;
            }
        }

        void Update()
        {
            if (!_isMoving) return;

            if (useNavMesh)
            {
                UpdateNavMeshMovement();
            }
            else
            {
                UpdateSimpleMovement();
            }
        }

        // ============================================
        // SIMPLE MOVEMENT (No NavMesh)
        // ============================================

        private void UpdateSimpleMovement()
        {
            Vector3 direction = _currentDestination - transform.position;
            direction.y = 0; // Keep on ground plane

            float distance = direction.magnitude;

            // Check arrival
            if (distance <= arrivalDistance)
            {
                OnArrived();
                return;
            }

            // Move
            Vector3 movement = direction.normalized * CurrentSpeed * Time.deltaTime;
            transform.position += movement;

            // Clamp to terrain/ground so NPC can't go underground
            ClampToGround();

            // Rotate
            if (rotateTowardMovement && direction.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, 
                    targetRotation, 
                    rotationSpeed * Time.deltaTime
                );
            }
        }

        /// <summary>
        /// Raycast down to find the ground and keep NPC above it.
        /// Prevents walking underground when not using NavMesh.
        /// </summary>
        private void ClampToGround()
        {
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 5f;
            if (Physics.Raycast(origin, Vector3.down, out hit, 20f))
            {
                float groundY = hit.point.y + 0.05f;
                if (transform.position.y < groundY)
                {
                    Vector3 pos = transform.position;
                    pos.y = groundY;
                    transform.position = pos;
                }
            }
        }

        // ============================================
        // NAVMESH MOVEMENT
        // ============================================

        private void UpdateNavMeshMovement()
        {
            // Check if agent has reached destination
            if (!navAgent.pathPending && navAgent.remainingDistance <= arrivalDistance)
            {
                OnArrived();
            }
        }

        // ============================================
        // PUBLIC METHODS
        // ============================================

        /// <summary>
        /// Start moving toward a destination.
        /// </summary>
        /// <param name="destination">World position to move to</param>
        /// <param name="onArrival">Optional callback when arrived</param>
        /// <param name="run">Should NPC run instead of walk?</param>
        public void SetDestination(Vector3 destination, Action onArrival = null, bool run = false)
        {
            _currentDestination = destination;
            onArrivalCallback = onArrival;
            _isRunning = run;
            _isMoving = true;

            if (useNavMesh)
            {
                navAgent.speed = CurrentSpeed;
                navAgent.SetDestination(destination);
                navAgent.isStopped = false;
            }
        }

        /// <summary>
        /// Stop movement immediately.
        /// </summary>
        public void Stop()
        {
            _isMoving = false;
            onArrivalCallback = null;

            if (useNavMesh)
            {
                navAgent.isStopped = true;
                navAgent.ResetPath();
            }
        }

        /// <summary>
        /// Check if a position is reachable (NavMesh mode only).
        /// </summary>
        public bool CanReach(Vector3 destination)
        {
            if (!useNavMesh) return true;

            NavMeshPath path = new NavMeshPath();
            navAgent.CalculatePath(destination, path);
            return path.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>
        /// Get remaining distance to destination.
        /// </summary>
        public float GetRemainingDistance()
        {
            if (!_isMoving) return 0;

            if (useNavMesh)
                return navAgent.remainingDistance;

            return Vector3.Distance(transform.position, _currentDestination);
        }

        /// <summary>
        /// Set movement speed.
        /// </summary>
        public void SetSpeed(float speed)
        {
            walkSpeed = speed;
            if (useNavMesh && !_isRunning)
            {
                navAgent.speed = speed;
            }
        }

        /// <summary>
        /// Toggle between walking and running.
        /// </summary>
        public void SetRunning(bool running)
        {
            _isRunning = running;
            if (useNavMesh)
            {
                navAgent.speed = CurrentSpeed;
            }
        }

        // ============================================
        // PRIVATE METHODS
        // ============================================

        private void OnArrived()
        {
            _isMoving = false;

            if (useNavMesh)
            {
                navAgent.isStopped = true;
            }

            // Fire callback
            var callback = onArrivalCallback;
            onArrivalCallback = null;
            callback?.Invoke();
        }

        // ============================================
        // GIZMOS
        // ============================================

        void OnDrawGizmosSelected()
        {
            if (_isMoving)
            {
                Gizmos.color = _isRunning ? Color.red : Color.green;
                Gizmos.DrawLine(transform.position, _currentDestination);
                Gizmos.DrawWireSphere(_currentDestination, arrivalDistance);
            }
        }
    }
}
