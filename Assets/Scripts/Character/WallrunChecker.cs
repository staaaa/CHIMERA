using System;
using Unity.VisualScripting;
using UnityEngine;

public class WallrunChecker : MonoBehaviour
{
    [SerializeField] private PlayerState playerState;

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall") && playerState.lastWallrunedWall != collision.gameObject && !playerState.isGrounded && !playerState.wallJumped)
        {
            Debug.Log("ENTER WALL");
            playerState.canWallrun = true;
            playerState.currentWallrunNormalVector = collision.contacts[0].normal;
            playerState.lastWallrunedWall = collision.gameObject;
            playerState.jumpsToConsume = playerState.maxJumps;
        }
    }
    
    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            playerState.canWallrun = false;
            playerState.currentWallrunNormalVector = new  Vector3(0, 0, 0);
            playerState.startedWallrun = false;
            Debug.Log("EXIT WALL");
        }
    }
}
