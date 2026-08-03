using UnityEngine;

[CreateAssetMenu(fileName = "PlayerState", menuName = "Scriptable Objects/PlayerState")]

public class PlayerState : ScriptableObject
{
    public void ResetState()
    {
        isGrounded = false;
        wallJumped = false;
        velocity = Vector3.zero;
        rotationVelocity = Vector2.zero;
        rotation = Vector2.zero;
        maxJumps = 0;
        jumpsToConsume = 0;
        canWallrun = false;
        currentWallrunNormalVector =  Vector3.zero;
        lastWallrunedWall = null;
        startedWallrun = false;
    }
    
    public bool isGrounded;
    public bool canWallrun;
    public bool startedWallrun;
    public bool wallJumped;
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
