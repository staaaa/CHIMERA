using UnityEngine;

namespace Perks
{
    public enum PerkEffect
    {
        MeleeDamage,
        RangedDamage,
        MoveSpeed,
        JumpForce
    }

    /// <summary>
    /// One perk. Every perk saved in a Resources/Perks folder is in the pool of perk machines.
    /// </summary>
    [CreateAssetMenu(fileName = "Perk", menuName = "Scriptable Objects/Perk")]
    public class PerkDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private PerkEffect effect;
        [Tooltip("Bonus of the first copy, 1 means +100%. Each next copy gives half of the previous one.")]
        [SerializeField] private float firstBonus = 1f;

        public string DisplayName => displayName;
        public string Description => description;
        public PerkEffect Effect => effect;

        /// <summary>Total bonus of all copies: 1, 1.5, 1.75 and so on for the first bonus of 1.</summary>
        public float GetTotalBonus(int copies)
        {
            return firstBonus * 2f * (1f - Mathf.Pow(0.5f, copies));
        }
    }
}
