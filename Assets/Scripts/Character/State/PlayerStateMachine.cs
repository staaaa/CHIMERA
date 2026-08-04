using System;
using UnityEngine;

public enum PlayerMovementState
{
    Grounded,
    Airborne,
    Wallrunning,
    WallJumped,
    InEquipment,
    InDialog
}

[CreateAssetMenu(fileName = "PlayerStateMachine", menuName = "Scriptable Objects/PlayerStateMachine")]
public class PlayerStateMachine : ScriptableObject
{
    [SerializeField, Tooltip("Current movement state (read-only in inspector)")]
    private PlayerMovementState currentState = PlayerMovementState.Grounded;

    private PlayerMovementState _previousState = PlayerMovementState.Grounded;

    /// <summary>
    /// Event fired whenever the state changes. Passes (previousState, newState).
    /// </summary>
    public event Action<PlayerMovementState, PlayerMovementState> OnStateChanged;

    public PlayerMovementState GetState() => currentState;

    public PlayerMovementState GetPreviousState() => _previousState;

    public void ChangeState(PlayerMovementState newState)
    {
        if (currentState == newState) return;

        _previousState = currentState;
        currentState = newState;

        Debug.Log($"[PlayerStateMachine] {_previousState} -> {currentState}");
        OnStateChanged?.Invoke(_previousState, currentState);
    }

    /// <summary>
    /// Returns true if the player is in a UI state that blocks movement and camera.
    /// </summary>
    public bool IsInUIState()
    {
        return currentState == PlayerMovementState.InEquipment ||
               currentState == PlayerMovementState.InDialog;
    }

    /// <summary>
    /// Returns true if the player is in any movement state (not in UI).
    /// </summary>
    public bool IsInMovementState()
    {
        return !IsInUIState();
    }

    public void ResetToDefault()
    {
        _previousState = currentState;
        currentState = PlayerMovementState.Grounded;
    }
}
