using UnityEngine;
using UnityEngine.AI;

namespace Enemies
{
    /// <summary>Walks on the NavMesh of the room.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class GroundEnemy : EnemyBase
    {
        private const float RepathInterval = 0.2f;
        // The player spends a lot of time in the air, enemies run to the place below
        private const float PlayerSampleDistance = 20f;
        private const float LeadTime = 0.4f;
        // How far around the player one path goes, a longer way is made of a few arcs
        private const float MaxTurn = 50f;

        private NavMeshAgent _agent;
        private float _nextRepathTime;

        public override bool IsFlying => false;
        public override float SpawnHeight => 1f;

        protected override void Awake()
        {
            base.Awake();
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = moveSpeed;
            _agent.updateRotation = false;
            // Paths of a big group are not computed in the same frame
            _nextRepathTime = Time.time + Random.Range(0f, RepathInterval);
        }

        protected void SetSpeed(float multiplier) => _agent.speed = moveSpeed * multiplier;

        /// <summary>The next move does not wait for its turn.</summary>
        protected void RepathNow() => _nextRepathTime = 0f;

        protected void ChasePlayer()
        {
            if (IsTimeToRepath()) MoveTo(GetPlayerGroundPosition());
        }

        /// <summary>Goes around the player to the place given by the squad.</summary>
        protected void Circle(float distance)
        {
            if (!IsTimeToRepath()) return;

            float wanted = Squad.GetAngle(this, Player);
            float current = EnemySquad.AngleAround(Player.position, transform.position);
            float turn = Mathf.Clamp(Mathf.DeltaAngle(current, wanted), -MaxTurn, MaxTurn);
            MoveTo(GetPlaceAroundPlayer(current + turn, distance));
        }

        /// <summary>A place on the ground with a straight way from it to the player.</summary>
        protected Vector3 GetPlaceAroundPlayer(float angle, float distance)
        {
            Vector3 center = GetPlayerGroundPosition();
            Vector3 lead = Vector3.ClampMagnitude(Squad.GetPlayerLead(Player, LeadTime), distance * 0.7f);
            Vector3 place = center + lead + EnemySquad.Direction(angle) * distance;
            // Stops at walls and edges
            return NavMesh.Raycast(center, place, out NavMeshHit hit, NavMesh.AllAreas) && hit.hit ? hit.position : place;
        }

        /// <summary>Is there a straight way on the ground.</summary>
        protected bool HasClearWay(Vector3 target)
        {
            return _agent.isOnNavMesh && !_agent.Raycast(target, out _);
        }

        protected bool HasArrived => !_agent.pathPending && (!_agent.hasPath || _agent.remainingDistance < 0.7f);

        protected void MoveTo(Vector3 target)
        {
            if (!_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            _agent.SetDestination(target);
        }

        protected void Stop()
        {
            if (_agent.isOnNavMesh && !_agent.isStopped)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }
        }

        protected override void ReturnTo(Vector3 position) => _agent.Warp(position);

        private bool IsTimeToRepath()
        {
            if (!_agent.isOnNavMesh || Time.time < _nextRepathTime) return false;
            _nextRepathTime = Time.time + RepathInterval;
            return true;
        }

        private Vector3 GetPlayerGroundPosition()
        {
            // Starts below the player's own collider
            Vector3 position = Player.position + Vector3.down * 1.05f;
            if (Physics.Raycast(position, Vector3.down, out RaycastHit hit, 50f, ObstacleMask, QueryTriggerInteraction.Ignore))
            {
                position = hit.point;
            }
            return NavMesh.SamplePosition(position, out NavMeshHit navHit, PlayerSampleDistance, NavMesh.AllAreas)
                ? navHit.position
                : position;
        }
    }
}
