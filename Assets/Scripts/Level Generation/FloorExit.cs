using UnityEngine;

namespace Level_Generation
{
    /// <summary>Walking into it takes the player to the next floor.</summary>
    public class FloorExit : MonoBehaviour
    {
        private bool _isUsed;

        private void OnTriggerEnter(Collider other)
        {
            if (_isUsed || other.GetComponentInParent<CharacterController>() == null) return;

            FloorManager floor = FindFirstObjectByType<FloorManager>();
            if (floor == null) return;

            _isUsed = true;
            floor.GoToNextFloor();
        }
    }
}
