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
            if (!Physics.SphereCast(playerCamera.position, aimRadius, playerCamera.forward, out RaycastHit hit, range,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            return interactable != null && interactable.CanInteract ? interactable : null;
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            if (Current != null && !stateMachine.IsInUIState()) Current.Interact(this);
        }
    }
}
