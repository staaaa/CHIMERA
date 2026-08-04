using UnityEngine;

[CreateAssetMenu(fileName = "PlayerState", menuName = "Scriptable Objects/PlayerState")]

public class PlayerState : ScriptableObject
{
    [Header("State Machine")]
    public PlayerStateMachine stateMachine;
    
    public void ResetState()
    {
        velocity = Vector3.zero;
        rotationVelocity = Vector2.zero;
        rotation = Vector2.zero;
        maxJumps = 0;
        jumpsToConsume = 0;
        currentWallrunNormalVector =  Vector3.zero;
        lastWallrunedWall = null;
        
        if (stateMachine != null)
            stateMachine.ResetToDefault();
    }
    
    public Vector3 velocity;
    
    //current player rotation, x is player capsule rotation, y is camera vertical rotation
    public Vector2 rotation;
    //current velocity of rotation
    public Vector2 rotationVelocity;

    public float maxJumps;
    public float jumpsToConsume;

    public Vector3 currentWallrunNormalVector;
    public GameObject lastWallrunedWall;
}
