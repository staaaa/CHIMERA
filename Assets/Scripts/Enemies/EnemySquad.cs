using System.Collections.Generic;
using UnityEngine;

namespace Enemies
{
    /// <summary>
    /// Enemies that fight together. It spreads them around the player and decides how many can attack at once,
    /// the rest circle around and wait for their turn.
    /// </summary>
    public class EnemySquad
    {
        private const float RefreshInterval = 0.25f;
        private const float DriftSpeed = 14f;
        private const float MaxPlayerSpeed = 25f;

        /// <summary>For enemies placed in a scene by hand, without a room.</summary>
        public static readonly EnemySquad WithoutRoom = new EnemySquad();

        /// <summary>One circle of enemies around the player, everybody has an own angle on it.</summary>
        private class Ring
        {
            public readonly List<EnemyBase> Members = new List<EnemyBase>();
            public readonly HashSet<EnemyBase> Attackers = new HashSet<EnemyBase>();
            public float Drift;
            public float NextRefreshTime;
        }

        private readonly Ring _ground = new Ring();
        private readonly Ring _air = new Ring();
        private Vector3 _lastPlayerPosition;
        private Vector3 _playerVelocity;
        private float _lastSampleTime = float.NegativeInfinity;

        public void Join(EnemyBase enemy)
        {
            Ring ring = GetRing(enemy);
            if (ring.Members.Contains(enemy)) return;
            if (ring.Members.Count == 0) ring.Drift = Random.value < 0.5f ? -DriftSpeed : DriftSpeed;
            ring.Members.Add(enemy);
            ring.NextRefreshTime = 0f;
        }

        public void Leave(EnemyBase enemy)
        {
            Ring ring = GetRing(enemy);
            ring.Attackers.Remove(enemy);
            if (ring.Members.Remove(enemy)) ring.NextRefreshTime = 0f;
        }

        /// <summary>Asks for a turn to attack. Call FinishAttack after it.</summary>
        public bool TryStartAttack(EnemyBase enemy)
        {
            Ring ring = GetRing(enemy);
            if (ring.Attackers.Contains(enemy)) return true;
            if (ring.Attackers.Count >= GetMaxAttackers(ring.Members.Count)) return false;
            ring.Attackers.Add(enemy);
            return true;
        }

        public void FinishAttack(EnemyBase enemy) => GetRing(enemy).Attackers.Remove(enemy);

        /// <summary>A third of the group, at least two and never more than eight.</summary>
        public static int GetMaxAttackers(int members) => Mathf.Clamp(Mathf.CeilToInt(members / 3f), 2, 8);

        /// <summary>Where the player will be soon, so that enemies cut the way instead of running behind.</summary>
        public Vector3 GetPlayerLead(Transform player, float time)
        {
            SamplePlayer(player);
            return _playerVelocity * time;
        }

        /// <summary>Direction from the player to the place of this enemy on the circle, in degrees.</summary>
        public float GetAngle(EnemyBase enemy, Transform player)
        {
            Ring ring = GetRing(enemy);
            if (Time.time >= ring.NextRefreshTime)
            {
                ring.NextRefreshTime = Time.time + RefreshInterval;
                Spread(ring, player.position);
            }
            return enemy.SquadAngle;
        }

        // Everybody keeps the order around the player, so nobody has to run through the others
        private static void Spread(Ring ring, Vector3 center)
        {
            List<EnemyBase> members = ring.Members;
            foreach (EnemyBase enemy in members) enemy.CurrentAngle = AngleAround(center, enemy.transform.position);
            members.Sort((a, b) => a.CurrentAngle.CompareTo(b.CurrentAngle));

            float step = 360f / members.Count;
            // The rotation of the whole circle that is the closest to where they are now
            float x = 0f;
            float y = 0f;
            for (int i = 0; i < members.Count; i++)
            {
                float difference = (members[i].CurrentAngle - i * step) * Mathf.Deg2Rad;
                x += Mathf.Cos(difference);
                y += Mathf.Sin(difference);
            }
            // Always a bit ahead, that makes the circle turn slowly
            float offset = Mathf.Atan2(y, x) * Mathf.Rad2Deg + ring.Drift;
            for (int i = 0; i < members.Count; i++) members[i].SquadAngle = offset + i * step;
        }

        private void SamplePlayer(Transform player)
        {
            float elapsed = Time.time - _lastSampleTime;
            if (elapsed < 0.05f) return;

            Vector3 velocity = (player.position - _lastPlayerPosition) / elapsed;
            velocity.y = 0f;
            // Anything faster is a teleport or the first sample
            if (elapsed > 1f || velocity.magnitude > MaxPlayerSpeed * 2f) velocity = Vector3.zero;
            _playerVelocity = Vector3.Lerp(_playerVelocity, Vector3.ClampMagnitude(velocity, MaxPlayerSpeed), 0.3f);
            _lastPlayerPosition = player.position;
            _lastSampleTime = Time.time;
        }

        private Ring GetRing(EnemyBase enemy) => enemy.IsFlying ? _air : _ground;

        public static float AngleAround(Vector3 center, Vector3 position)
        {
            return Mathf.Atan2(position.x - center.x, position.z - center.z) * Mathf.Rad2Deg;
        }

        public static Vector3 Direction(float angle) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
    }
}
