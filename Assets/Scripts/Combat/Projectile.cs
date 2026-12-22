using UnityEngine;

namespace Character.Combat
{
    /// <summary>Flies straight and stops at the first thing it hits. Slow enough to be dodged.</summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 25f;
        [SerializeField] private float radius = 0.2f;

        private Vector3 _direction;
        private float _remainingRange;
        private float _damage;
        private LayerMask _hitMask;

        public void Launch(Vector3 direction, float range, float damage, LayerMask hitMask)
        {
            _direction = direction.normalized;
            _remainingRange = range;
            _damage = damage;
            _hitMask = hitMask;
        }

        private void Update()
        {
            float step = Mathf.Min(speed * Time.deltaTime, _remainingRange);

            if (Physics.SphereCast(transform.position, radius, _direction, out RaycastHit hit, step, _hitMask,
                    QueryTriggerInteraction.Ignore))
            {
                hit.collider.GetComponentInParent<IDamagable>()?.TakeDamage(_damage, TypeOfDamage.RANGED);
                Destroy(gameObject);
                return;
            }

            transform.position += _direction * step;
            _remainingRange -= step;
            if (_remainingRange <= 0f) Destroy(gameObject);
        }
    }
}
