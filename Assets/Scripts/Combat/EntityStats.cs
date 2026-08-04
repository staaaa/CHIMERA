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
        
        //DAMAGE DEALING
        [SerializeField] private float meleeDamageMultiplier = 1;
        [SerializeField] private float rangedDamageMultiplier = 1f;
        [SerializeField] private float bareFistsDamage = 5f;
        [SerializeField] private float bareFistsRateOfFire = 1.5f;

        public float MeleeMultiplier => meleeDamageMultiplier;
        public float RangedMultiplier => rangedDamageMultiplier;
        public float BareFistsDamage => bareFistsDamage;
        public float BareFistsRateOfFire => bareFistsRateOfFire;

        private void Awake()
        {
            _health = maxHealth;
        }


        public void TakeDamage(float amount, TypeOfDamage source)
        {
            if (source == TypeOfDamage.MELEE)
            {
                amount /= meleeResistance;
            }
            else if (source == TypeOfDamage.RANGED)
            {
                amount /= rangedResistance;
            }
            _health -= amount;
            
            Debug.Log($"[{gameObject.name}] Otrzymał {amount} obrażeń typu {source}! Aktualne HP: {_health}/{maxHealth}");
        }

        public void Heal(float amount)
        {
            if (_health + amount > maxHealth)
            {
                _health = maxHealth;
            }
            else
            {
                _health += amount;
            }
        }
    }
}