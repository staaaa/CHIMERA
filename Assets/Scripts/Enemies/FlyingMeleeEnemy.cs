using UnityEngine;

namespace Enemies
{
    /// <summary>Circles above the player, dives when it is its turn, hits and flies back up.</summary>
    public class FlyingMeleeEnemy : FlyingEnemy
    {
        [SerializeField] private float attackDistance = 2f;
        [SerializeField] private float circleDistance = 6f;
        [SerializeField] private float circleHeight = 4f;
        [Tooltip("From this distance it can start a dive.")]
        [SerializeField] private float diveDistance = 12f;
        [SerializeField] private float diveSpeedMultiplier = 1.6f;
        [Tooltip("A dive that takes longer is given up.")]
        [SerializeField] private float diveTime = 2.5f;
        [Tooltip("Break between dives.")]
        [SerializeField] private Vector2 diveBreak = new Vector2(1f, 2.5f);

        private bool _isDiving;
        private float _diveEnd;
        private float _nextDiveTime;

        protected override void OnActivated()
        {
            base.OnActivated();
            _nextDiveTime = Time.time + Random.Range(0f, diveBreak.y);
        }

        protected override void Tick()
        {
            FacePlayer(true);

            if (!_isDiving)
            {
                CirclePlayer(Squad.GetAngle(this, Player), circleDistance, circleHeight);
                if (Time.time < _nextDiveTime || DistanceToPlayer > diveDistance || !CanSeePlayer() || !Squad.TryStartAttack(this)) return;
                _isDiving = true;
                _diveEnd = Time.time + diveTime;
                return;
            }

            // Stops at arm's length instead of pushing into the player
            Vector3 away = (transform.position - Player.position).normalized;
            FlyTowards(Player.position + away * (attackDistance * 0.75f), diveSpeedMultiplier);

            bool isClose = DistanceToPlayer <= attackDistance;
            if (isClose) Combat.AttackWithRightHand(Player.position - transform.position);
            if (!isClose && Time.time < _diveEnd) return;

            _isDiving = false;
            _nextDiveTime = Time.time + Random.Range(diveBreak.x, diveBreak.y);
            Squad.FinishAttack(this);
        }
    }
}
