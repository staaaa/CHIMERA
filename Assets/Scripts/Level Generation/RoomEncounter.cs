using System;
using System.Collections.Generic;
using Enemies;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Level_Generation
{
    public enum EncounterState
    {
        Waiting,
        Spawned,
        Fight,
        Cleared
    }

    /// <summary>Enemies of one room, from spawning to the last kill.</summary>
    public class RoomEncounter : MonoBehaviour
    {
        private readonly List<EnemyBase> _alive = new List<EnemyBase>();
        private Transform _container;
        private bool _isSafe;

        public EncounterState State { get; private set; } = EncounterState.Waiting;
        /// <summary>Lets the enemies of this room act together.</summary>
        public EnemySquad Squad { get; } = new EnemySquad();
        public int AliveCount => _alive.Count;
        public IReadOnlyList<EnemyBase> Alive => _alive;

        public event Action<RoomEncounter> Cleared;

        /// <param name="isSafe">A safe room never has enemies.</param>
        public void Prepare(bool isSafe)
        {
            _isSafe = isSafe;

            foreach (EnemyBase enemy in _alive)
            {
                if (enemy != null) enemy.Defeated -= OnEnemyDefeated;
            }
            _alive.Clear();
            RemoveContainer();

            State = _isSafe ? EncounterState.Cleared : EncounterState.Waiting;
        }

        /// <summary>Creates enemies. They stand still and can't be hurt until StartFight.</summary>
        public void Spawn(EnemyTable table, Difficulty difficulty, int floor, Transform player)
        {
            if (State != EncounterState.Waiting) return;
            State = EncounterState.Spawned;

            _container = new GameObject("Enemies").transform;
            _container.SetParent(transform, false);

            var room = GetComponent<Room>();
            SpawnPoint[] points = GetComponentsInChildren<SpawnPoint>();
            foreach (int index in SpawnCalculator.SelectPoints(room.Category, points.Length, difficulty, floor, () => Random.value))
            {
                SpawnPoint point = points[index];
                EnemyBase prefab = table.Pick(point.IsFlying);
                if (prefab == null) continue;

                Vector3 position = point.transform.position + Vector3.up * prefab.SpawnHeight;
                EnemyBase enemy = Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), _container);
                enemy.Initialize(player, room);
                enemy.Defeated += OnEnemyDefeated;
                _alive.Add(enemy);
            }
        }

        public void StartFight()
        {
            if (State != EncounterState.Spawned) return;
            State = EncounterState.Fight;

            foreach (EnemyBase enemy in _alive) enemy.Activate();
            if (_alive.Count == 0) Finish();
        }

        private void OnEnemyDefeated(EnemyBase enemy)
        {
            enemy.Defeated -= OnEnemyDefeated;
            _alive.Remove(enemy);
            if (_alive.Count == 0 && State == EncounterState.Fight) Finish();
        }

        private void Finish()
        {
            State = EncounterState.Cleared;
            RemoveContainer();
            Cleared?.Invoke(this);
        }

        // Projectiles in the air are kept there too, so they disappear together with the enemies
        private void RemoveContainer()
        {
            if (_container == null) return;
            _container.gameObject.SetActive(false);
            Destroy(_container.gameObject);
            _container = null;
        }
    }
}
