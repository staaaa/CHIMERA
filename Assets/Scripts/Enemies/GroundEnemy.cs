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

        protected void ChasePlayer()
        {
            if (!_agent.isOnNavMesh || Time.time < _nextRepathTime) return;
            _nextRepathTime = Time.time + RepathInterval;

            _agent.isStopped = false;
            _agent.SetDestination(GetPlayerGroundPosition());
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
