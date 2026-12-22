using System;
using System.Collections.Generic;
using UnityEngine;

public enum PlayerMovementState
{
    Grounded,
    Airborne,
    Wallrunning,
    WallJumped,
    InEquipment,
    InDialog,
    InPerkWindow
}

/// <summary>
/// Keeps the movement state and the opened UI windows separately, so that windows can be opened and closed
/// in any order without losing the movement state underneath.
/// </summary>
[CreateAssetMenu(fileName = "PlayerStateMachine", menuName = "Scriptable Objects/PlayerStateMachine")]
public class PlayerStateMachine : ScriptableObject
{
    [SerializeField, Tooltip("Current state (read-only in inspector)")]
    private PlayerMovementState currentState = PlayerMovementState.Grounded;

    private PlayerMovementState _movementState = PlayerMovementState.Grounded;
    private PlayerMovementState _previousState = PlayerMovementState.Grounded;
    private readonly List<PlayerMovementState> _openWindows = new List<PlayerMovementState>();

    /// <summary>
    /// Event fired whenever the state changes. Passes (previousState, newState).
    /// Movement changes are reported also while a window is open.
    /// </summary>
    public event Action<PlayerMovementState, PlayerMovementState> OnStateChanged;

    /// <summary>
    /// The opened window if there is one, the movement state otherwise.
    /// </summary>
    public PlayerMovementState GetState() => currentState;

    /// <summary>
    /// The movement state, no matter if a window is open.
    /// </summary>
    public PlayerMovementState GetMovementState() => _movementState;

    public PlayerMovementState GetPreviousState() => _previousState;

    public static bool IsUIState(PlayerMovementState state)
    {
        return state == PlayerMovementState.InEquipment ||
               state == PlayerMovementState.InDialog ||
               state == PlayerMovementState.InPerkWindow;
    }

    /// <summary>
    /// Changes the movement state. Windows are handled by OpenWindow and CloseWindow.
    /// </summary>
    public void ChangeState(PlayerMovementState newState)
    {
        if (IsUIState(newState))
        {
            OpenWindow(newState);
            return;
        }

        if (_movementState == newState) return;

        PlayerMovementState previous = _movementState;
        _movementState = newState;
        _previousState = previous;
        RefreshCurrentState();
        OnStateChanged?.Invoke(previous, newState);
    }

    public void OpenWindow(PlayerMovementState window)
    {
        PlayerMovementState previous = currentState;
        _openWindows.Add(window);
        AfterWindowChange(previous);
    }

    public void CloseWindow(PlayerMovementState window)
    {
        PlayerMovementState previous = currentState;
        if (!_openWindows.Remove(window)) return;
        AfterWindowChange(previous);
    }

    /// <summary>
    /// Returns true if the player is in a UI state that blocks movement and camera.
    /// </summary>
    public bool IsInUIState() => _openWindows.Count > 0;

    /// <summary>
    /// Returns true if the player is in any movement state (not in UI).
    /// </summary>
    public bool IsInMovementState() => !IsInUIState();

    public void ResetToDefault()
    {
        _openWindows.Clear();
        _previousState = PlayerMovementState.Grounded;
        _movementState = PlayerMovementState.Grounded;
        currentState = PlayerMovementState.Grounded;
    }

    private void RefreshCurrentState()
    {
        currentState = IsInUIState() ? _openWindows[_openWindows.Count - 1] : _movementState;
    }

    private void AfterWindowChange(PlayerMovementState previous)
    {
        RefreshCurrentState();

        // The cursor is needed as long as any window is open
        Cursor.lockState = IsInUIState() ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = IsInUIState();

        if (previous == currentState) return;
        _previousState = previous;
        OnStateChanged?.Invoke(previous, currentState);
    }
}
