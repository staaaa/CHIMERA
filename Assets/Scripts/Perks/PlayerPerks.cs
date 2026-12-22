using System.Collections.Generic;
using System.Linq;
using Character.Combat;
using UnityEngine;

namespace Perks
{
    /// <summary>Perks taken by the player. They last until the game is closed, nothing is saved.</summary>
    [RequireComponent(typeof(EntityStats))]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerPerks : MonoBehaviour
    {
        private readonly Dictionary<PerkDefinition, int> _copies = new Dictionary<PerkDefinition, int>();
        private EntityStats _stats;
        private CharacterController _character;

        private void Awake()
        {
            _stats = GetComponent<EntityStats>();
            _character = GetComponent<CharacterController>();
        }

        public int GetCopies(PerkDefinition perk) => _copies.TryGetValue(perk, out int count) ? count : 0;

        public void Add(PerkDefinition perk)
        {
            _copies[perk] = GetCopies(perk) + 1;
            Apply();
        }

        private void Apply()
        {
            _stats.MeleeBonusMultiplier = GetMultiplier(PerkEffect.MeleeDamage);
            _stats.RangedBonusMultiplier = GetMultiplier(PerkEffect.RangedDamage);
            _character.SpeedMultiplier = GetMultiplier(PerkEffect.MoveSpeed);
            _character.JumpMultiplier = GetMultiplier(PerkEffect.JumpForce);
        }

        private float GetMultiplier(PerkEffect effect)
        {
            return 1f + _copies.Where(p => p.Key.Effect == effect).Sum(p => p.Key.GetTotalBonus(p.Value));
        }
    }
}
