using UnityEngine;

namespace Character.Combat
{
    public class WeaponStats : MonoBehaviour
    {
        [Header("Weapon Combat Stats")]
        [Tooltip("Is this a Melee or Ranged weapon?")]
        public TypeOfDamage DamageType = TypeOfDamage.MELEE;
        
        [Tooltip("Base damage dealt by this weapon.")]
        public float BaseDamage = 10f;
        
        [Tooltip("How far the attack reaches (meters).")]
        public float Range = 2f;
        
        [Tooltip("Attacks per second. Lower value = slower, Higher value = faster.")]
        public float RateOfFire = 1f;

        // Optionally, for melee, we could define the size of the hitbox
        [Tooltip("Size of the melee hitbox (Only used if DamageType is MELEE)")]
        public Vector3 MeleeHitboxSize = new Vector3(1f, 1f, 1f);
    }
}
