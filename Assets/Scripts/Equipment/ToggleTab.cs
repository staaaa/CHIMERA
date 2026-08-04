using UnityEngine;
using UnityEngine.InputSystem;

namespace Equipment
{
    public class ToggleTab : MonoBehaviour
    {
        [Header("UI Refferences")]
        [SerializeField] private GameObject dropShadow;
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private InputActionReference openEq;
        [SerializeField] private PlayerStateMachine stateMachine;

        void Start()
        {
            inventoryPanel.SetActive(false);
            dropShadow.SetActive(false);
        }
        
        private void OnEnable()
        {
            openEq.action.Enable();
            openEq.action.performed += OpenEquipment;
        }

        private void OnDisable()
        {
            openEq.action.Disable();
            openEq.action.performed -= OpenEquipment;
        }
        
        void OpenEquipment(InputAction.CallbackContext context)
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
    }
}