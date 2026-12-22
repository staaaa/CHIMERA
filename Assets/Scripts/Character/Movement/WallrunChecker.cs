using UnityEngine;

public class WallrunChecker : MonoBehaviour
{
    // Ceilings, floors and door sills are tagged as walls too, only a vertical surface can be used for wallrun
    private const float MaxVerticalNormal = 0.3f;

    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;

    private void OnCollisionStay(Collision collision)
    {
        var state = stateMachine.GetMovementState();
        
        if (collision.gameObject.CompareTag("Wall") 
            && playerState.lastWallrunedWall != collision.gameObject 
            && state != PlayerMovementState.Grounded 
            && state != PlayerMovementState.WallJumped
            && TryGetWallNormal(collision, out Vector3 normal))
        {
            playerState.currentWallrunNormalVector = normal;
            playerState.lastWallrunedWall = collision.gameObject;
            playerState.jumpsToConsume = playerState.maxJumps;
            stateMachine.ChangeState(PlayerMovementState.Wallrunning);
        }
    }
    
    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            if (stateMachine.GetMovementState() == PlayerMovementState.Wallrunning)
            {
                stateMachine.ChangeState(PlayerMovementState.Airborne);
            }
            playerState.currentWallrunNormalVector = Vector3.zero;
        }
    }

    private static bool TryGetWallNormal(Collision collision, out Vector3 normal)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 candidate = collision.GetContact(i).normal;
            if (Mathf.Abs(candidate.y) > MaxVerticalNormal) continue;

            candidate.y = 0f;
            normal = candidate.normalized;
            return true;
        }

        normal = Vector3.zero;
        return false;
    }
}
