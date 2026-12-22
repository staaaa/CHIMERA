using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Comes closer until it can see the player, then shoots and keeps changing its place. Backs off when the player is near.
    /// </summary>
    public class ShooterEnemy : GroundEnemy
    {
        [SerializeField] private float shootingDistance = 22f;
        [SerializeField] private Vector2 firstShotDelay = new Vector2(0.5f, 2f);
        [Tooltip("Distance from the player it likes to shoot from.")]
        [SerializeField] private Vector2 preferredDistance = new Vector2(10f, 17f);
        [Tooltip("With the player closer than this it runs away.")]
        [SerializeField] private float panicDistance = 6f;
        [Tooltip("Time in one place.")]
        [SerializeField] private Vector2 standTime = new Vector2(1f, 2.5f);

        private const int PlaceAttempts = 4;

        private float _canShootTime;
        private float _nextMoveTime;
        private bool _isMoving;

        protected override void OnActivated()
        {
            base.OnActivated();
            _canShootTime = Time.time + Random.Range(firstShotDelay.x, firstShotDelay.y);
            _nextMoveTime = Time.time + Random.Range(0f, standTime.y);
        }

        protected override void Tick()
        {
            FacePlayer(false);

            if (DistanceToPlayer > shootingDistance || !CanSeePlayer(ShotRadius))
            {
                // On the way to a new place it is fine to lose sight for a moment
                if (_isMoving && !HasArrived) return;
                _isMoving = false;
                ChasePlayer();
                return;
            }

            if (Time.time >= _canShootTime) Combat.AttackWithRightHand(Player.position - transform.position);

            if (_isMoving && HasArrived)
            {
                _isMoving = false;
                _nextMoveTime = Time.time + Random.Range(standTime.x, standTime.y);
            }
            if (_isMoving) return;

            bool isPlayerTooClose = DistanceToPlayer < panicDistance;
            if (isPlayerTooClose || Time.time >= _nextMoveTime) _isMoving = TryChangePlace();
            if (!_isMoving) Stop();
        }

        private bool TryChangePlace()
        {
            float angle = EnemySquad.AngleAround(Player.position, transform.position);
            for (int i = 0; i < PlaceAttempts; i++)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                Vector3 place = GetPlaceAroundPlayer(angle + side * Random.Range(20f, 50f),
                    Random.Range(preferredDistance.x, preferredDistance.y));
                if ((place - Player.position).magnitude < panicDistance || !HasClearWay(place)) continue;
                MoveTo(place);
                return true;
            }
            // Cornered, tries again soon
            _nextMoveTime = Time.time + 0.5f;
            return false;
        }
    }
}
