using System;
using Character.Combat;
using Enemies;
using UnityEngine;

namespace Level_Generation
{
    /// <summary>Runs the game on floors: starts them, moves the player and resets the floor after death.</summary>
    [RequireComponent(typeof(LevelGenerator))]
    public class FloorManager : MonoBehaviour
    {
        // Safety net, there is nothing below the level that could stop the fall
        private const float MaxFallBelowFloor = 40f;

        [SerializeField] private Difficulty difficulty = Difficulty.Medium;
        [SerializeField] private EnemyTable enemyTable;
        [Tooltip("Lies next to the player at the start of the game.")]
        [SerializeField] private WorldItem startingItem;

        private LevelGenerator _generator;
        private CharacterController _character;
        private EntityStats _playerStats;
        private float _lowestPoint;
        private bool _resetRequested;
        private bool _nextFloorRequested;

        public int CurrentFloor { get; private set; }
        public Transform Player => _character != null ? _character.transform : null;
        public LevelGenerator Generator => _generator;
        /// <summary>The room with enemies that the player is entering or fighting in, null outside of a fight.</summary>
        public RoomEncounter ActiveEncounter { get; private set; }

        public event Action<int> FloorStarted;

        private void Start()
        {
            _generator = GetComponent<LevelGenerator>();
            _character = FindFirstObjectByType<CharacterController>();
            _playerStats = _character.GetComponent<EntityStats>();
            _playerStats.Died += OnPlayerDied;

            StartFloor(1);
            if (startingItem != null && _generator.StartRoom != null) PlaceStartingItem();
        }

        private void OnDestroy()
        {
            if (_playerStats != null) _playerStats.Died -= OnPlayerDied;
        }

        // Changes of the whole floor wait for the end of the frame, they can be requested in the middle of an attack
        private void LateUpdate()
        {
            if (Player != null && Player.position.y < _lowestPoint - MaxFallBelowFloor) _resetRequested = true;

            if (_resetRequested)
            {
                _playerStats.ResetHealth();
                PrepareFloor();
            }
            else if (_nextFloorRequested)
            {
                StartFloor(CurrentFloor + 1);
            }
            _nextFloorRequested = false;
            _resetRequested = false;
        }

        // The first free place around the player, starting from the front
        private void PlaceStartingItem()
        {
            const float distance = 3.6f;
            Vector3 center = _generator.StartRoom.GetPlayerSpawnPosition();
            Vector3 spot = center;
            for (int angle = 0; angle < 360; angle += 45)
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 candidate = center + direction * distance;
                bool isFree = !Physics.SphereCast(center, 0.5f, direction, out _, distance, 1, QueryTriggerInteraction.Ignore);
                bool isSameLevel = Physics.Raycast(candidate, Vector3.down, 1.3f, 1, QueryTriggerInteraction.Ignore);
                if (!isFree || !isSameLevel) continue;
                spot = candidate;
                break;
            }
            Instantiate(startingItem).Appear(spot, Quaternion.Euler(0f, 90f, 0f));
        }

        public void GoToNextFloor() => _nextFloorRequested = true;

        /// <summary>The same layout from the beginning. Perks stay with the player.</summary>
        public void ResetFloor() => _resetRequested = true;

        public void SpawnEnemies(Room room)
        {
            room.Encounter.Spawn(enemyTable, difficulty, CurrentFloor, Player);
            ActiveEncounter = room.Encounter;
        }

        public void StartFight(Room room) => room.Encounter.StartFight();

        private void StartFloor(int floor)
        {
            if (!_generator.GenerateLevel()) return;
            CurrentFloor = floor;

            _lowestPoint = float.PositiveInfinity;
            foreach (Room room in _generator.Rooms)
            {
                _lowestPoint = Mathf.Min(_lowestPoint, room.transform.position.y);
                room.Encounter.Cleared += OnRoomCleared;
            }

            PrepareFloor();
            FloorStarted?.Invoke(floor);
        }

        private void PrepareFloor()
        {
            foreach (Room room in _generator.Rooms)
            {
                room.Encounter.Prepare(room == _generator.StartRoom || room.Category == RoomCategory.PerkMachine);
            }
            RefreshDoors();
            ActiveEncounter = null;
            _character.Teleport(_generator.StartRoom.GetPlayerSpawnPosition());
        }

        private void OnRoomCleared(RoomEncounter encounter)
        {
            RefreshDoors();
            ActiveEncounter = null;
        }

        private void RefreshDoors()
        {
            foreach (Transition transition in _generator.Transitions) transition.ResetDoors(this);
        }

        private void OnPlayerDied(EntityStats stats) => ResetFloor();
    }
}
