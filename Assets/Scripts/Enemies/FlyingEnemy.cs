using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Enemies
{
    /// <summary>
    /// Flies straight at its target. When something is in the way, it follows the path on the ground, just higher.
    /// </summary>
    public abstract class FlyingEnemy : EnemyBase
    {
        private const float Radius = 0.5f;
        private const float Skin = 0.05f;
        private const float RepathInterval = 0.3f;
        private const float PathHeight = 2f;
        private const float MaxTurn = 50f;

        [SerializeField] private float acceleration = 30f;
        [Tooltip("Flying enemies push each other away when they are closer than this.")]
        [SerializeField] private float separationDistance = 2f;

        private static readonly List<FlyingEnemy> Flock = new List<FlyingEnemy>();

        private readonly Vector3[] _corners = new Vector3[16];
        private NavMeshPath _path;
        private Vector3 _detour;
        private bool _hasDetour;
        private float _nextRepathTime;
        private Vector3 _velocity;

        public override bool IsFlying => true;
        public override float SpawnHeight => 0f;

        protected override void Awake()
        {
            base.Awake();
            _path = new NavMeshPath();
            _nextRepathTime = Time.time + Random.Range(0f, RepathInterval);
        }

        private void OnEnable() => Flock.Add(this);

        protected override void OnDisable()
        {
            base.OnDisable();
            Flock.Remove(this);
        }

        /// <summary>Flies to a place around the player, along the circle and not through its middle.</summary>
        protected void CirclePlayer(float angle, float distance, float height)
        {
            float current = EnemySquad.AngleAround(Player.position, transform.position);
            float turn = Mathf.Clamp(Mathf.DeltaAngle(current, angle), -MaxTurn, MaxTurn);
            FlyTowards(Player.position + EnemySquad.Direction(current + turn) * distance + Vector3.up * height);
        }

        protected void FlyTowards(Vector3 target, float speedMultiplier = 1f)
        {
            float speed = moveSpeed * speedMultiplier;
            if (Time.time >= _nextRepathTime)
            {
                _nextRepathTime = Time.time + RepathInterval;
                _hasDetour = !CanSeePlayer() && TryFindDetour(out _detour);
            }

            Vector3 toTarget = (_hasDetour ? _detour : target) - transform.position;
            // Slows down close to the target instead of circling around it
            Vector3 wanted = Vector3.ClampMagnitude(toTarget * 4f, speed) + GetSeparation() * moveSpeed;
            Fly(Vector3.ClampMagnitude(wanted, speed));
        }

        private void Fly(Vector3 wantedVelocity)
        {
            _velocity = Vector3.MoveTowards(_velocity, wantedVelocity, acceleration * Time.deltaTime);
            Vector3 step = _velocity * Time.deltaTime;

            // Slides along walls, the second pass handles corners
            for (int i = 0; i < 2 && step.sqrMagnitude > 0.000001f; i++)
            {
                if (!Physics.SphereCast(transform.position, Radius, step.normalized, out RaycastHit hit,
                        step.magnitude + Skin, ObstacleMask, QueryTriggerInteraction.Ignore))
                {
                    transform.position += step;
                    return;
                }

                Vector3 free = step.normalized * Mathf.Max(0f, hit.distance - Skin);
                transform.position += free;
                step = Vector3.ProjectOnPlane(step - free, hit.normal);
                _velocity = Vector3.ProjectOnPlane(_velocity, hit.normal);
            }
        }

        private bool TryFindDetour(out Vector3 detour)
        {
            detour = default;
            // The player's ray starts below the player's own collider
            if (!TryGetGround(transform.position, out Vector3 from) ||
                !TryGetGround(Player.position + Vector3.down * 1.05f, out Vector3 to)) return false;
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path)) return false;

            int count = _path.GetCornersNonAlloc(_corners);
            for (int i = 1; i < count; i++)
            {
                detour = _corners[i] + Vector3.up * PathHeight;
                if ((detour - transform.position).sqrMagnitude > 2f) return true;
            }
            return false;
        }

        private bool TryGetGround(Vector3 position, out Vector3 ground)
        {
            ground = position;
            if (Physics.Raycast(position, Vector3.down, out RaycastHit hit, 60f, ObstacleMask, QueryTriggerInteraction.Ignore))
            {
                ground = hit.point;
            }
            if (!NavMesh.SamplePosition(ground, out NavMeshHit navHit, 6f, NavMesh.AllAreas)) return false;
            ground = navHit.position;
            return true;
        }

        private Vector3 GetSeparation()
        {
            Vector3 push = Vector3.zero;
            foreach (FlyingEnemy other in Flock)
            {
                if (other == this) continue;
                Vector3 away = transform.position - other.transform.position;
                float distance = away.magnitude;
                if (distance >= separationDistance || distance < 0.001f) continue;
                push += away / distance * (1f - distance / separationDistance);
            }
            return push;
        }
    }
}
