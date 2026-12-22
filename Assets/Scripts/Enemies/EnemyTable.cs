using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Enemies
{
    /// <summary>
    /// Enemy types and how often they appear. A spawn point uses only types that fit it, on the ground or in the air.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyTable", menuName = "Scriptable Objects/EnemyTable")]
    public class EnemyTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public EnemyBase prefab;
            [Min(0f)] public float weight = 1f;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public EnemyBase Pick(bool flying)
        {
            List<Entry> matching = entries.Where(e => e.prefab != null && e.prefab.IsFlying == flying && e.weight > 0f).ToList();
            float roll = Random.value * matching.Sum(e => e.weight);

            foreach (Entry entry in matching)
            {
                roll -= entry.weight;
                if (roll <= 0f) return entry.prefab;
            }
            return matching.Count > 0 ? matching[matching.Count - 1].prefab : null;
        }
    }
}
