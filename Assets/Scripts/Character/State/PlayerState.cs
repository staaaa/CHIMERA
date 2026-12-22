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
        LastWall = null;
        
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

    /// <summary>The wall of the current or last wallrun, it can't be used again before touching the floor.</summary>
    public WallSurface? LastWall { get; set; }
}
