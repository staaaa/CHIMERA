using UnityEngine;

namespace Level_Generation
{
    /// <summary>A door at the end of a corridor. Its forward axis points out of the corridor.</summary>
    public class Door : MonoBehaviour
    {
        [SerializeField] private GameObject panel;

        public bool IsOpen => !panel.activeSelf;

        public void SetOpen(bool open)
        {
            panel.SetActive(!open);
        }

        /// <summary>Distance from the door plane, positive outside of the corridor.</summary>
        public float DistanceOutside(Vector3 worldPoint)
        {
            return Vector3.Dot(worldPoint - transform.position, transform.forward);
        }
    }
}
