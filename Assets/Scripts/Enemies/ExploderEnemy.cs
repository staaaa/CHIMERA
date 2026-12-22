using System.Collections;
using Character.Combat;
using UnityEngine;

namespace Enemies
{
    /// <summary>Runs at the player, stops close and explodes. Killed before that, it does no harm.</summary>
    public class ExploderEnemy : GroundEnemy
    {
        [SerializeField] private float triggerDistance = 3f;
        [SerializeField] private float fuseTime = 0.7f;
        [SerializeField] private float explosionRadius = 4f;
        [SerializeField] private float explosionDamage = 20f;

        private bool _isFuseLit;

        protected override void Tick()
        {
            if (_isFuseLit) return;
            FacePlayer(false);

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
