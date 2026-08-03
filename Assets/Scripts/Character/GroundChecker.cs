using System;
using UnityEngine;

public class GroundChecker : MonoBehaviour
{
    [SerializeField] private PlayerState playerState;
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
        if (other.CompareTag("Floor"))
        {
            if (_jumpCooldownTimer > 0f) return;
            playerState.isGrounded = true;
            playerState.startedWallrun = false;
            playerState.lastWallrunedWall = null;
            playerState.jumpsToConsume = playerState.maxJumps;
            playerState.wallJumped = false;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Floor"))
        {
            playerState.isGrounded = false;
        }
    }
}
