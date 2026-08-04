using UnityEngine;

namespace Character.Combat
{
    [RequireComponent(typeof(EntityStats))]
    public class EnemyCombatController : MonoBehaviour
    {
        [Header("Weapons")]
        [SerializeField] private WeaponStats leftHandWeapon;
        [SerializeField] private WeaponStats rightHandWeapon;

        [Header("References")]
        [SerializeField] private Transform meleeOrigin;
        [SerializeField] private Transform rangedOrigin; // e.g. muzzle or head
        [SerializeField] private LayerMask attackHitMask = ~0;

        private EntityStats _stats;

        private float _leftHandCooldownTime;
        private float _rightHandCooldownTime;

        private void Awake()
        {
            _stats = GetComponent<EntityStats>();
            
            // Ensure gizmo drawer exists
            if (FindFirstObjectByType<AttackGizmoDrawer>() == null)
            {
                var drawer = new GameObject("AttackGizmoDrawer");
                drawer.AddComponent<AttackGizmoDrawer>();
            }
        }

        // To be called by AI State Machine
        public void AttackWithLeftHand(Vector3 targetDirection)
        {
            if (Time.time < _leftHandCooldownTime) return;

            ExecuteAttack(leftHandWeapon, targetDirection, ref _leftHandCooldownTime);
        }

        // To be called by AI State Machine
        public void AttackWithRightHand(Vector3 targetDirection)
        {
            if (Time.time < _rightHandCooldownTime) return;

            ExecuteAttack(rightHandWeapon, targetDirection, ref _rightHandCooldownTime);
        }

        private void ExecuteAttack(WeaponStats weapon, Vector3 direction, ref float cooldownTimer)
        {
            if (weapon != null)
            {
                cooldownTimer = Time.time + (1f / weapon.RateOfFire);

                if (weapon.DamageType == TypeOfDamage.MELEE)
                {
                    float finalDmg = weapon.BaseDamage * _stats.MeleeMultiplier;
                    AttackResolver.ResolveMeleeAttack(meleeOrigin, transform.root, weapon.MeleeHitboxSize, weapon.Range, finalDmg, attackHitMask);
                }
                else if (weapon.DamageType == TypeOfDamage.RANGED)
                {
                    float finalDmg = weapon.BaseDamage * _stats.RangedMultiplier;
                    AttackResolver.ResolveRangedAttack(rangedOrigin, transform.root, direction, weapon.Range, finalDmg, attackHitMask);
                }
            }
            else
            {
                // Bare Fists Fallback
                cooldownTimer = Time.time + (1f / _stats.BareFistsRateOfFire);
                
                float finalDmg = _stats.BareFistsDamage * _stats.MeleeMultiplier;
                Vector3 bareFistsHitbox = new Vector3(1f, 1f, 1f);
                float bareFistsRange = 1.5f;

                AttackResolver.ResolveMeleeAttack(meleeOrigin, transform.root, bareFistsHitbox, bareFistsRange, finalDmg, attackHitMask);
            }
        }
    }
}
