using UnityEngine;
using UnityEngine.InputSystem;

namespace Interaction
{
    /// <summary>Lets the player use the object in front of the camera.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private Transform playerCamera;
        [SerializeField] private PlayerStateMachine stateMachine;
        [SerializeField] private float range = 4f;
        [SerializeField] private float aimRadius = 0.3f;

        private readonly RaycastHit[] _hits = new RaycastHit[32];

        /// <summary>Where the player looks, without up and down.</summary>
        public Vector3 ViewDirection => Quaternion.Euler(0f, playerCamera.eulerAngles.y, 0f) * Vector3.forward;

        /// <summary>The object that can be used now, null if there is none.</summary>
        public IInteractable Current { get; private set; }

        private void OnEnable()
        {
            interactAction.action.Enable();
            interactAction.action.performed += OnInteract;
        }

        private void OnDisable()
        {
            interactAction.action.Disable();
            interactAction.action.performed -= OnInteract;
        }

        private void Update()
        {
            Current = stateMachine.IsInUIState() ? null : FindInteractable();
        }

        private IInteractable FindInteractable()
        {
            WorldItem item = FindItem();
            if (item != null) return item;

            if (!Physics.SphereCast(playerCamera.position, aimRadius, playerCamera.forward, out RaycastHit hit, range,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            return interactable != null && interactable.CanInteract ? interactable : null;
        }

        // Items are triggers, so they need their own search
        private WorldItem FindItem()
        {
            int count = Physics.SphereCastNonAlloc(playerCamera.position, aimRadius, playerCamera.forward, _hits, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

            WorldItem closest = null;
            float closestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].distance >= closestDistance || !_hits[i].collider.TryGetComponent(out WorldItem item)) continue;
                // Not through walls
                if (Physics.Linecast(playerCamera.position, item.Center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                closest = item;
                closestDistance = _hits[i].distance;
            }
            return closest;
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            if (Current != null && !stateMachine.IsInUIState()) Current.Interact(this);
        }
    }
}
