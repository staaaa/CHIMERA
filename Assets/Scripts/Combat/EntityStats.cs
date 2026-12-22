using System;
using UnityEngine;

namespace Character.Combat
{
    public class EntityStats: MonoBehaviour, IDamagable
    {
        //DAMAGE RECEIVING
        [SerializeField] private float maxHealth;
        private float _health;
        
        [SerializeField] private float meleeResistance = 1;
        [SerializeField] private float rangedResistance = 1;
        
        [Tooltip("Destroy the object when health drops to 0. The player handles death separately.")]
        [SerializeField] private bool destroyOnDeath;
        
        //DAMAGE DEALING
        [SerializeField] private float meleeDamageMultiplier = 1;
        [SerializeField] private float rangedDamageMultiplier = 1f;
        [SerializeField] private float bareFistsDamage = 5f;
        [SerializeField] private float bareFistsRateOfFire = 1.5f;

        public float MeleeMultiplier => meleeDamageMultiplier * MeleeBonusMultiplier;
        public float RangedMultiplier => rangedDamageMultiplier * RangedBonusMultiplier;
        public float BareFistsDamage => bareFistsDamage;
        public float BareFistsRateOfFire => bareFistsRateOfFire;

        // Set by perks
        public float MeleeBonusMultiplier { get; set; } = 1f;
        public float RangedBonusMultiplier { get; set; } = 1f;

        public float Health => _health;
        public float MaxHealth => maxHealth;
        public bool IsDead { get; private set; }
        public bool IsInvulnerable { get; set; }

        /// <summary>Passes (current health, max health).</summary>
        public event Action<float, float> HealthChanged;
        public event Action<EntityStats> Died;

        private void Awake()
        {
            _health = maxHealth;
        }


        public void TakeDamage(float amount, TypeOfDamage source)
        {
            if (IsDead || IsInvulnerable) return;

            if (source == TypeOfDamage.MELEE)
            {
                amount /= meleeResistance;
            }
            else if (source == TypeOfDamage.RANGED)
            {
                amount /= rangedResistance;
            }
            _health = Mathf.Max(0f, _health - amount);
            
            Debug.Log($"[{gameObject.name}] Otrzymał {amount} obrażeń typu {source}! Aktualne HP: {_health}/{maxHealth}");
            HealthChanged?.Invoke(_health, maxHealth);

            if (_health <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;

            _health = Mathf.Min(maxHealth, _health + amount);
            HealthChanged?.Invoke(_health, maxHealth);
        }

        public void Kill()
        {
            if (IsDead) return;
            _health = 0f;
            HealthChanged?.Invoke(_health, maxHealth);
            Die();
        }

        /// <summary>Back to full health, also after death.</summary>
        public void ResetHealth()
        {
            IsDead = false;
            _health = maxHealth;
            HealthChanged?.Invoke(_health, maxHealth);
        }

        private void Die()
        {
            IsDead = true;
            Died?.Invoke(this);
            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
