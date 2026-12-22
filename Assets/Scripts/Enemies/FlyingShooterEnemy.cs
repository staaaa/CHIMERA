using UnityEngine;

namespace Enemies
{
    /// <summary>Flies around the player at a distance and shoots, from time to time it turns back.</summary>
    public class FlyingShooterEnemy : FlyingEnemy
    {
        [SerializeField] private float shootingDistance = 22f;
        [SerializeField] private float preferredDistance = 12f;
        [SerializeField] private float preferredHeight = 4f;
        [SerializeField] private Vector2 firstShotDelay = new Vector2(0.5f, 2f);
        [Tooltip("Time of flying around in one direction.")]
        [SerializeField] private Vector2 turnTime = new Vector2(2f, 5f);

        private float _canShootTime;
        private float _nextTurnTime;
        private float _side;

        protected override void OnActivated()
        {
            base.OnActivated();
            _canShootTime = Time.time + Random.Range(firstShotDelay.x, firstShotDelay.y);
            _side = Random.value < 0.5f ? -1f : 1f;
        }

        protected override void Tick()
        {
            FacePlayer(true);

            if (Time.time >= _nextTurnTime)
            {
                _nextTurnTime = Time.time + Random.Range(turnTime.x, turnTime.y);
                _side = -_side;
            }
            CirclePlayer(EnemySquad.AngleAround(Player.position, transform.position) + _side * 30f, preferredDistance, preferredHeight);

            if (Time.time >= _canShootTime && DistanceToPlayer <= shootingDistance && CanSeePlayer(ShotRadius))
            {
                Combat.AttackWithRightHand(Player.position - transform.position);
            }
        }
    }
}
