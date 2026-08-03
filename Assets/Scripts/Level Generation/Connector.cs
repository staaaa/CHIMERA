using UnityEngine;

namespace Level_Generation
{
    public class Connector: MonoBehaviour
    {
        public bool isUsed;
        private void OnDrawGizmos()
        {
            Gizmos.color = isUsed ? Color.red : Color.green;
            Gizmos.DrawSphere(transform.position, 0.2f);

            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, transform.forward * 1.5f);
        }
    }
    
}