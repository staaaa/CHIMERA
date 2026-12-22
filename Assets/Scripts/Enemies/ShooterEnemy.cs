using UnityEngine;

namespace Enemies
{
    /// <summary>Comes closer until it can see the player, then stands and shoots.</summary>
    public class ShooterEnemy : GroundEnemy
    {
        [SerializeField] private float shootingDistance = 22f;
        [SerializeField] private Vector2 firstShotDelay = new Vector2(0.5f, 2f);

        private float _canShootTime;

        protected override void OnActivated() => _canShootTime = Time.time + Random.Range(firstShotDelay.x, firstShotDelay.y);

        protected override void Tick()
        {
            FacePlayer(false);

            if (DistanceToPlayer > shootingDistance || !CanSeePlayer(ShotRadius))
            {
                ChasePlayer();
                return;
            }

            Stop();
            if (Time.time >= _canShootTime) Combat.AttackWithRightHand(Player.position - transform.position);
        }
    }
}
