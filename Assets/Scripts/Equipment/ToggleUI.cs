using UnityEngine;
using UnityEngine.InputSystem;

namespace Equipment
{
    public class ToggleTab : MonoBehaviour
    {
        [Header("UI Refferences")]
        [SerializeField] private GameObject dropShadow;
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private InputActionReference openEq;
        [SerializeField] private InputActionReference openMap;
        [SerializeField] private PlayerStateMachine stateMachine;

        void Start()
        {
            inventoryPanel.SetActive(false);
            mapPanel.SetActive(false);
            dropShadow.SetActive(false);
        }
        
        private void OnEnable()
        {
            openEq.action.Enable();
            openEq.action.performed += ToggleEq;
            
            openMap.action.Enable();
            openMap.action.performed += ToggleMap;
        }

        private void OnDisable()
        {
            openEq.action.Disable();
            openEq.action.performed -= ToggleEq;
            
            openMap.action.Disable();
            openMap.action.performed -= ToggleMap;
        }
        
        void ToggleEq(InputAction.CallbackContext context)
        {
            bool isOpening = !inventoryPanel.activeSelf;
            if (isOpening && IsOtherWindowOpen()) return;
            
            inventoryPanel.SetActive(isOpening);
            dropShadow.SetActive(isOpening);
            
            if (isOpening)
            {
                stateMachine.OpenWindow(PlayerMovementState.InEquipment);
            }
            else
            {
                stateMachine.CloseWindow(PlayerMovementState.InEquipment);
            }
        }

        void ToggleMap(InputAction.CallbackContext context)
        {
            bool isOpening = !mapPanel.activeSelf;
            if (isOpening && IsOtherWindowOpen()) return;
            mapPanel.SetActive(isOpening);

            if (isOpening)
            {
                stateMachine.OpenWindow(PlayerMovementState.InEquipment);
            }
            else
            {
                stateMachine.CloseWindow(PlayerMovementState.InEquipment);
            }
        }

        // Equipment and map can be open together, but not on top of a dialog or the perk window
        private bool IsOtherWindowOpen()
        {
            return stateMachine.IsInUIState() && stateMachine.GetState() != PlayerMovementState.InEquipment;
        }
    }
}