using System;
using Character.Combat;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Common part of all enemies. In a room an enemy waits for Activate. Placed in a scene by hand, it starts on its own.
    /// </summary>
    [RequireComponent(typeof(EntityStats))]
    [RequireComponent(typeof(EnemyCombatController))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public const string LayerName = "Enemy";

        // Projectiles are a bit smaller, so they do not hit the edges of covers
        protected const float ShotRadius = 0.35f;

        [SerializeField] protected float moveSpeed = 10f;
        [SerializeField] private float turnSpeed = 720f;

        private Room _room;
        private Vector3 _spawnPosition;
        private bool _isInitialized;

        protected Transform Player { get; private set; }
        protected EntityStats PlayerStats { get; private set; }
        protected EntityStats Stats { get; private set; }
        protected EnemyCombatController Combat { get; private set; }
        /// <summary>Everything solid except for other enemies.</summary>
        protected int ObstacleMask { get; private set; }

        public abstract bool IsFlying { get; }
        /// <summary>How high above the spawn point the middle of the enemy is.</summary>
        public abstract float SpawnHeight { get; }
        public bool IsActive { get; private set; }

        protected EnemySquad Squad { get; private set; } = EnemySquad.WithoutRoom;
        /// <summary>Place around the player given by the squad, in degrees.</summary>
        public float SquadAngle { get; set; }
        /// <summary>Used by the squad for sorting.</summary>
        public float CurrentAngle { get; set; }

        public event Action<EnemyBase> Defeated;

        protected float DistanceToPlayer => Vector3.Distance(transform.position, Player.position);

        protected virtual void Awake()
        {
            Stats = GetComponent<EntityStats>();
            Combat = GetComponent<EnemyCombatController>();
            ObstacleMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(LayerName);
            Stats.Died += OnDied;
            Stats.IsInvulnerable = true;
            _spawnPosition = transform.position;
        }

        protected virtual void Start()
        {
            if (_isInitialized) return;

            CharacterController character = FindFirstObjectByType<CharacterController>();
            if (character == null) return;
            Initialize(character.transform, null);
            Activate();
        }

        public void Initialize(Transform player, Room room)
        {
            _isInitialized = true;
            _room = room;
            Player = player;
            PlayerStats = player.GetComponent<EntityStats>();
            if (room != null) Squad = room.Encounter.Squad;
        }

        public void Activate()
        {
            IsActive = true;
            Stats.IsInvulnerable = false;
            Squad.Join(this);
            OnActivated();
        }

        protected virtual void OnDisable() => Squad.Leave(this);

        private void Update()
        {
            if (!IsActive || Player == null || Stats.IsDead) return;

            // The room opens after the last kill, so nobody can get lost outside of it
            if (_room != null && !_room.ContainsPoint(transform.position)) ReturnTo(_spawnPosition);

            Tick();
        }

        protected abstract void Tick();
        protected virtual void OnActivated() { }
        protected virtual void ReturnTo(Vector3 position) => transform.position = position;

        protected void FacePlayer(bool withPitch)
        {
            Vector3 direction = Player.position - transform.position;
            if (!withPitch) direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        /// <param name="radius">Free space needed around the line, for example for a projectile.</param>
        protected bool CanSeePlayer(float radius = 0f)
        {
            Vector3 toPlayer = Player.position - transform.position;
            var ray = new Ray(transform.position, toPlayer);
            RaycastHit hit;
            bool isHit = radius > 0f
                ? Physics.SphereCast(ray, radius, out hit, toPlayer.magnitude, ObstacleMask, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(ray, out hit, toPlayer.magnitude, ObstacleMask, QueryTriggerInteraction.Ignore);
            return !isHit || hit.transform.IsChildOf(Player);
        }

        private void OnDied(EntityStats stats)
        {
            Defeated?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
