using System;
using Unity.VisualScripting;
using UnityEngine;

public class WallrunChecker : MonoBehaviour
{
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;

    private void OnCollisionStay(Collision collision)
    {
        if (stateMachine.IsInUIState()) return;
        
        var state = stateMachine.GetState();
        
        if (collision.gameObject.CompareTag("Wall") 
            && playerState.lastWallrunedWall != collision.gameObject 
            && state != PlayerMovementState.Grounded 
            && state != PlayerMovementState.WallJumped)
        {
            Debug.Log("ENTER WALL");
            playerState.currentWallrunNormalVector = collision.contacts[0].normal;
            playerState.lastWallrunedWall = collision.gameObject;
            playerState.jumpsToConsume = playerState.maxJumps;
            stateMachine.ChangeState(PlayerMovementState.Wallrunning);
        }
    }
    
    private void OnCollisionExit(Collision collision)
    {
        if (stateMachine.IsInUIState()) return;
        
        if (collision.gameObject.CompareTag("Wall"))
        {
            if (stateMachine.GetState() == PlayerMovementState.Wallrunning)
            {
                stateMachine.ChangeState(PlayerMovementState.Airborne);
            }
            playerState.currentWallrunNormalVector = Vector3.zero;
            Debug.Log("EXIT WALL");
        }
    }
}
