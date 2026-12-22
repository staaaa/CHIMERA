using UnityEngine;

namespace Enemies
{
    /// <summary>Always runs at the player and hits in melee.</summary>
    public class ChaserEnemy : GroundEnemy
    {
        [SerializeField] private float attackDistance = 2f;

        protected override void Tick()
        {
            FacePlayer(false);

            if (DistanceToPlayer > attackDistance)
            {
                ChasePlayer();
                return;
            }

            Stop();
            Combat.AttackWithRightHand(Player.position - transform.position);
        }
    }
}
