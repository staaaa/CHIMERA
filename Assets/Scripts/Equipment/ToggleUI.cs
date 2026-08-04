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
            
            inventoryPanel.SetActive(isOpening);
            dropShadow.SetActive(isOpening);
            
            if (isOpening)
            {
                stateMachine.ChangeState(PlayerMovementState.InEquipment);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                // Restore to the previous movement state before equipment was opened
                stateMachine.ChangeState(stateMachine.GetPreviousState());
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void ToggleMap(InputAction.CallbackContext context)
        {
            bool isOpening = !mapPanel.activeSelf;
            mapPanel.SetActive(isOpening);

            if (isOpening)
            {
                stateMachine.ChangeState(PlayerMovementState.InEquipment);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                stateMachine.ChangeState(stateMachine.GetPreviousState());
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }
}