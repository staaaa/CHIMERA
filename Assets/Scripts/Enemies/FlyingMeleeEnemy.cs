using UnityEngine;

namespace Enemies
{
    /// <summary>Flies at the player and hits in melee.</summary>
    public class FlyingMeleeEnemy : FlyingEnemy
    {
        [SerializeField] private float attackDistance = 2f;

        protected override void Tick()
        {
            FacePlayer(true);

            // Stops at arm's length instead of pushing into the player
            Vector3 away = (transform.position - Player.position).normalized;
            FlyTowards(Player.position + away * (attackDistance * 0.75f));

            if (DistanceToPlayer <= attackDistance) Combat.AttackWithRightHand(Player.position - transform.position);
        }
    }
}
