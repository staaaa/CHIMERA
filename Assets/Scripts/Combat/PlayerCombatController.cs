using Equipment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Character.Combat
{
    [RequireComponent(typeof(EntityStats))]
    public class PlayerCombatController : MonoBehaviour
    {
        [Header("Inputs")]
        [SerializeField] private InputActionReference leftHandAttackAction;
        [SerializeField] private InputActionReference rightHandAttackAction;

        [Header("References")]
        [SerializeField] private Camera playerCamera; // Used for ranged raycasts
        [SerializeField] private Transform meleeOrigin; // E.g., the player's body or hand
        [SerializeField] private LayerMask attackHitMask = ~0; // Default to everything
        [SerializeField] private PlayerStateMachine stateMachine;

        [Header("VFX")]
        [SerializeField] private GameObject bareFistVFXPrefab;
        [SerializeField] private Transform vfxCanvasTransform;
        [SerializeField] private HeldItemView heldItems;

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

        private void OnEnable()
        {
            leftHandAttackAction?.action?.Enable();
            rightHandAttackAction?.action?.Enable();
        }

        private void OnDisable()
        {
            leftHandAttackAction?.action?.Disable();
            rightHandAttackAction?.action?.Disable();
        }

        private void Update()
        {
            bool isLeftPressed = leftHandAttackAction != null && leftHandAttackAction.action.IsPressed();
            bool isRightPressed = rightHandAttackAction != null && rightHandAttackAction.action.IsPressed();
            if (stateMachine.IsInUIState()) return;
            if (isLeftPressed && Time.time >= _leftHandCooldownTime) // Left Hand
            {
                ExecuteAttack(GearType.LEFTHAND, ref _leftHandCooldownTime);
            }

            if (isRightPressed && Time.time >= _rightHandCooldownTime) // Right Hand
            {
                ExecuteAttack(GearType.RIGHTHAND, ref _rightHandCooldownTime);
            }
        }

        private void ExecuteAttack(GearType handSlot, ref float cooldownTimer)
        {
            bool isLeftHand = handSlot == GearType.LEFTHAND;
            WeaponStats weapon = null;
            
            if (EquipmentManager.Instance != null && EquipmentManager.Instance.GetItemInGearSlot(handSlot, out Item item))
            {
                weapon = item.GetComponent<WeaponStats>();
            }

            if (weapon != null)
            {
                // Weapon Attack
                cooldownTimer = Time.time + (1f / weapon.RateOfFire);
                
                if (weapon.DamageType == TypeOfDamage.MELEE)
                {
                    float finalDmg = weapon.BaseDamage * _stats.MeleeMultiplier;
                    AttackResolver.ResolveMeleeAttack(meleeOrigin, transform.root, weapon.MeleeHitboxSize, weapon.Range, finalDmg, attackHitMask);
                }
                else if (weapon.DamageType == TypeOfDamage.RANGED)
                {
                    float finalDmg = weapon.BaseDamage * _stats.RangedMultiplier;
                    Vector3 end = AttackResolver.ResolveRangedAttack(playerCamera.transform, transform.root, playerCamera.transform.forward, weapon.Range, finalDmg, attackHitMask);
                    if (heldItems != null) heldItems.ShowShot(handSlot, end);
                }
            }
            else
            {
                // Bare Fists Fallback
                cooldownTimer = Time.time + (1f / _stats.BareFistsRateOfFire);
                
                float finalDmg = _stats.BareFistsDamage * _stats.MeleeMultiplier;
                Vector3 bareFistsHitbox = new Vector3(5f, 5f, 5f);
                float bareFistsRange = 1.5f;

                AttackResolver.ResolveMeleeAttack(meleeOrigin, transform.root, bareFistsHitbox, bareFistsRange, finalDmg, attackHitMask);
                SpawnVFX(bareFistVFXPrefab, isLeftHand);
            }
        }

        private void SpawnVFX(GameObject vfxPrefab, bool mirror)
        {
            if (vfxPrefab == null || vfxCanvasTransform == null) return;
            var instance = Instantiate(vfxPrefab, vfxCanvasTransform);
            var vfx = instance.GetComponent<AttackVFX>();
            if (vfx != null)
            {
                vfx.Init(mirror);
            }
        }
    }
}

