using UnityEngine;
using UnityEngine.AI;

public class AINavigation : MonoBehaviour
{
    [SerializeField] private Transform player;
     [SerializeField] private NavMeshAgent agent;
     [SerializeField] private Transform[] patrolPoints;
     [SerializeField] private float sightRange = 10f;
     [SerializeField] private float fov = 120;
     [SerializeField] private  float verticalFov = 90f; 
     [SerializeField] private float closeRangeDetection = 2.5f;
     [SerializeField] private float rotationSpeed = 5f;
     [SerializeField] private float loseSightDelay = 2f;

    private int _currentPatrolIndex;
    private bool _playerSpotted;
    private float _lastSeenTimer;
    private Vector3 _lastKnownPosition;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (player == null)
        {
            var character = FindFirstObjectByType<CharacterController>();
            if (character != null) player = character.transform;
        }
        GoToNextPatrolPoint();
    }

    void Update()
    {
        if (player == null) return;
        bool canSeeNow = CanSeePlayer();

        if (canSeeNow)
        {
            _playerSpotted = true;
            _lastSeenTimer = loseSightDelay;
            _lastKnownPosition = player.position;
            agent.SetDestination(player.position);
            
            RotateTowards(player.position);
        }
        else if (_playerSpotted)
        {
            _lastSeenTimer -= Time.deltaTime;
            
            agent.SetDestination(_lastKnownPosition);
            RotateTowards(_lastKnownPosition);

            if (_lastSeenTimer <= 0f)
            {
                _playerSpotted = false;
                GoToNextPatrolPoint();
            }
        }
        else if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            GoToNextPatrolPoint();
        }
    }

    private void RotateTowards(Vector3 targetPos)
    {
        Vector3 dir = (targetPos - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    private bool CanSeePlayer()
    {
        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > sightRange) return false;

        if (dist <= closeRangeDetection)
        {
            return HasLineOfSight();
        }

        Vector3 dirToPlayer = (player.position - transform.position).normalized;
        
        Vector3 flatDir = dirToPlayer;
        flatDir.y = 0f;
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;

        float horizontalAngle = Vector3.Angle(flatForward, flatDir);
        if (horizontalAngle > fov / 2f) return false;
        
        float verticalAngle = Vector3.Angle(dirToPlayer, flatDir.normalized);
        if (verticalAngle > verticalFov / 2f) return false;

        return HasLineOfSight();
    }
    
    bool HasLineOfSight()
    {
        Vector3 eyePos = transform.position + Vector3.up * 1.5f;
        Vector3 dirToPlayer = (player.position - eyePos).normalized;
        float dist = Vector3.Distance(eyePos, player.position);

        if (Physics.Raycast(eyePos, dirToPlayer, out RaycastHit hit, dist + 0.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player || hit.transform.IsChildOf(player);
        }
        return false;
    }

    void GoToNextPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;
        agent.SetDestination(patrolPoints[_currentPatrolIndex].position);
        _currentPatrolIndex = (_currentPatrolIndex + 1) % patrolPoints.Length;
    }
}