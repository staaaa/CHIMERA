using System;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Tooltip("Mouse sensitivity options")] 
    [SerializeField] private Vector2 sensitivity;
    [SerializeField] private Vector2 acceleration;
    
    [Tooltip("Player state")] 
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;
    
    [Tooltip("Camera")] 
    [SerializeField] private Transform cameraHolder;
    
    private InputSystem_Actions _actions;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        _actions = new InputSystem_Actions();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnEnable()
    {
        _actions.MovementController.Enable();
    }

    private void OnDisable()
    {
        _actions.MovementController.Disable();
    }

    // Update is called once per frame
    void LateUpdate()
    {
        transform.position = cameraHolder.position;
        
        // Block camera rotation when in UI state
        if (stateMachine.IsInUIState()) return;
        
        Vector2 lookInput = _actions.MovementController.Look.ReadValue<Vector2>();
        
        playerState.rotation.x += lookInput.x * sensitivity.x * GameSettings.MouseSensitivity;
        playerState.rotation.y += lookInput.y * sensitivity.y * GameSettings.MouseSensitivity;

        playerState.rotation.y = Mathf.Clamp(playerState.rotation.y, -90f, 90f);
        transform.localEulerAngles = new Vector3(-playerState.rotation.y, playerState.rotation.x, 0);
    }
}
