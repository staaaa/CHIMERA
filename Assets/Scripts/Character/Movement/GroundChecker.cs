using System;
using UnityEngine;

public class GroundChecker : MonoBehaviour
{
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;
    [SerializeField] private float jumpCooldown = 0.1f;
    
    private BoxCollider _boxCollider;
    private float _jumpCooldownTimer;

    public void NotifyJumped()
    {
        _jumpCooldownTimer = jumpCooldown;
    }

    private void Update()
    {
        _jumpCooldownTimer -= Time.deltaTime;
    }

    private void Start()
    {
        _boxCollider = GetComponent<BoxCollider>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (stateMachine.IsInUIState()) return;
        
        if (other.CompareTag("Floor"))
        {
            if (_jumpCooldownTimer > 0f) return;
            stateMachine.ChangeState(PlayerMovementState.Grounded);
            playerState.lastWallrunedWall = null;
            playerState.jumpsToConsume = playerState.maxJumps;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (stateMachine.IsInUIState()) return;
        
        if (other.CompareTag("Floor"))
        {
            if (stateMachine.GetState() == PlayerMovementState.Grounded)
            {
                stateMachine.ChangeState(PlayerMovementState.Airborne);
            }
        }
    }
}
