using UnityEngine;

public class GroundChecker : MonoBehaviour
{
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;
    [SerializeField] private float jumpCooldown = 0.1f;
    
    private float _jumpCooldownTimer;
    private float _lastFloorContactTime = float.NegativeInfinity;

    public void NotifyJumped()
    {
        _jumpCooldownTimer = jumpCooldown;
    }

    private void FixedUpdate()
    {
        _jumpCooldownTimer -= Time.fixedDeltaTime;

        // OnTriggerExit is not sent when the floor gets destroyed or disabled, so the contact is checked by time.
        // OnTriggerStay comes once per physics step.
        bool lostFloor = Time.fixedTime - _lastFloorContactTime > Time.fixedDeltaTime * 1.5f;
        if (lostFloor && stateMachine.GetMovementState() == PlayerMovementState.Grounded)
        {
            stateMachine.ChangeState(PlayerMovementState.Airborne);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Floor")) return;
        
        _lastFloorContactTime = Time.fixedTime;
        if (_jumpCooldownTimer > 0f) return;
        
        stateMachine.ChangeState(PlayerMovementState.Grounded);
        playerState.lastWallrunedWall = null;
        playerState.jumpsToConsume = playerState.maxJumps;
    }
}
