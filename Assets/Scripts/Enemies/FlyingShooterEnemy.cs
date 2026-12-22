using UnityEngine;

namespace Enemies
{
    /// <summary>Keeps its distance above the player and shoots.</summary>
    public class FlyingShooterEnemy : FlyingEnemy
    {
        [SerializeField] private float shootingDistance = 22f;
        [SerializeField] private float preferredDistance = 12f;
        [SerializeField] private float preferredHeight = 4f;
        [SerializeField] private Vector2 firstShotDelay = new Vector2(0.5f, 2f);

        private float _canShootTime;

        protected override void OnActivated() => _canShootTime = Time.time + Random.Range(firstShotDelay.x, firstShotDelay.y);

        protected override void Tick()
        {
            FacePlayer(true);

            Vector3 away = transform.position - Player.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            FlyTowards(Player.position + away.normalized * preferredDistance + Vector3.up * preferredHeight);

            if (Time.time >= _canShootTime && DistanceToPlayer <= shootingDistance && CanSeePlayer(ShotRadius))
            {
                Combat.AttackWithRightHand(Player.position - transform.position);
            }
        }
    }
}
