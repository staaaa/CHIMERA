using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Surrounds the player together with the others, jumps in when it is its turn, hits and backs off.
    /// </summary>
    public class ChaserEnemy : GroundEnemy
    {
        private enum Phase { Surround, Attack, Retreat }

        [SerializeField] private float attackDistance = 2f;
        [Tooltip("Distance from the player while waiting for a turn.")]
        [SerializeField] private float circleDistance = 6f;
        [Tooltip("From this distance it can start an attack.")]
        [SerializeField] private float lungeDistance = 11f;
        [SerializeField] private float lungeSpeedMultiplier = 1.5f;
        [Tooltip("An attack that takes longer is given up, somebody else gets the turn.")]
        [SerializeField] private float lungeTime = 3f;
        [SerializeField] private Vector2 retreatTime = new Vector2(0.6f, 1.2f);
        [Tooltip("Break between attacks.")]
        [SerializeField] private Vector2 attackBreak = new Vector2(0.3f, 1.2f);

        private Phase _phase;
        private float _phaseEnd;
        private float _nextAttackTime;
        private float _distanceOffset;

        protected override void OnActivated()
        {
            base.OnActivated();
            // Two loose circles instead of one perfect line
            _distanceOffset = Random.Range(0f, 3f);
            _nextAttackTime = Time.time + Random.Range(0f, attackBreak.y);
        }

        protected override void Tick()
        {
            FacePlayer(false);

            switch (_phase)
            {
                case Phase.Surround:
                    Circle(circleDistance + _distanceOffset);
                    if (Time.time >= _nextAttackTime && DistanceToPlayer <= lungeDistance && Squad.TryStartAttack(this))
                        StartPhase(Phase.Attack, lungeTime, lungeSpeedMultiplier);
                    break;

                case Phase.Attack:
                    Attack();
                    break;

                case Phase.Retreat:
                    Circle(circleDistance + _distanceOffset);
                    if (Time.time < _phaseEnd) break;
                    _nextAttackTime = Time.time + Random.Range(attackBreak.x, attackBreak.y);
                    StartPhase(Phase.Surround, 0f, 1f);
                    break;
            }
        }

        private void Attack()
        {
            if (DistanceToPlayer <= attackDistance)
            {
                Stop();
                Combat.AttackWithRightHand(Player.position - transform.position);
            }
            else if (Time.time < _phaseEnd)
            {
                ChasePlayer();
                return;
            }

            Squad.FinishAttack(this);
            StartPhase(Phase.Retreat, Random.Range(retreatTime.x, retreatTime.y), 1f);
        }

        private void StartPhase(Phase phase, float duration, float speedMultiplier)
        {
            _phase = phase;
            _phaseEnd = Time.time + duration;
            SetSpeed(speedMultiplier);
            RepathNow();
        }
    }
}
