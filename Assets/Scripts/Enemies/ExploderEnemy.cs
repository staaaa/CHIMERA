using System.Collections;
using Character.Combat;
using UnityEngine;

namespace Enemies
{
    /// <summary>Sneaks to its side of the player, then runs in, stops close and explodes. Killed before that, it does no harm.</summary>
    public class ExploderEnemy : GroundEnemy
    {
        [SerializeField] private float triggerDistance = 3f;
        [SerializeField] private float fuseTime = 0.7f;
        [SerializeField] private float explosionRadius = 4f;
        [SerializeField] private float explosionDamage = 20f;

        [Tooltip("From this distance it can start the final run.")]
        [SerializeField] private float rushDistance = 12f;
        [SerializeField] private float circleDistance = 9f;
        [Tooltip("Time of circling before the final run.")]
        [SerializeField] private Vector2 rushDelay = new Vector2(0.5f, 3f);

        private bool _isFuseLit;
        private bool _isRushing;
        private float _circleTime;

        protected override void OnActivated()
        {
            base.OnActivated();
            _circleTime = Random.Range(rushDelay.x, rushDelay.y);
        }

        protected override void Tick()
        {
            if (_isFuseLit) return;
            FacePlayer(false);

            if (!_isRushing && DistanceToPlayer > triggerDistance)
            {
                Circle(circleDistance);
                if (DistanceToPlayer <= rushDistance) _circleTime -= Time.deltaTime;
                if (_circleTime > 0f) return;
                _isRushing = true;
                RepathNow();
            }

            if (DistanceToPlayer > triggerDistance || !CanSeePlayer())
            {
                ChasePlayer();
                return;
            }

            _isFuseLit = true;
            Stop();
            StartCoroutine(ExplodeAfterFuse());
        }

        private IEnumerator ExplodeAfterFuse()
        {
            yield return new WaitForSeconds(fuseTime);

            if (DistanceToPlayer <= explosionRadius && CanSeePlayer())
            {
                PlayerStats.TakeDamage(explosionDamage, TypeOfDamage.EXPLOSION);
            }
            Stats.Kill();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
