using UnityEngine;

namespace Level_Generation
{
    /// <summary>A place where an enemy can appear. Points on the ground lie on the floor, flying ones in the air.</summary>
    public class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private bool isFlying;

        public bool IsFlying => isFlying;

        private void OnDrawGizmos()
        {
            Gizmos.color = isFlying ? Color.cyan : Color.magenta;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
