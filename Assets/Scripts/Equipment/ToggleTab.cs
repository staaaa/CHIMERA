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
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
            dropShadow.SetActive(!dropShadow.activeSelf);
        }
    }
}