using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterController : MonoBehaviour
{
    [Header("Horizontal Movement")]
    [SerializeField] private float maxVelocity;
    [SerializeField] private float moveAcceleration;
    [SerializeField] private float moveDeceleration;
    
    [Header("Vertical Movement")]
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] private float fallingAcceleration;
    [SerializeField] private float maxFallingSpeed;
    [SerializeField] private float gravityStrength;
    
    [Header("Bhop & Jump Settings")]
    [SerializeField] private float jumpForce;
    [SerializeField] private float strafeAcceleration;
    
    [Header("Wallrun")]
    [SerializeField] private float wallrunGraceTime = 2.0f;
    [SerializeField] private float wallrunJumpBoost = 5.0f;

    [Header("Gameobject references")]
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;
    [SerializeField] private Camera _camera;
    [SerializeField] private GroundChecker _groundChecker;
    
    private Rigidbody _rb;
    private InputSystem_Actions _actions;
    private Vector2 input;
    
    //buffers and timers
    private float _jumpBufferTimer;
    private bool _wasJumpPressed;
    private float _wallrunGraceTimer;

    // Set by perks
    public float SpeedMultiplier { get; set; } = 1f;
    public float JumpMultiplier { get; set; } = 1f;

    private float MaxVelocity => maxVelocity * SpeedMultiplier;
    private float JumpForce => jumpForce * JumpMultiplier;
    
    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _actions = new InputSystem_Actions();
        playerState.ResetState();
        
        //HARDCODED FOR NOW, HAVE TO CREATE INIT SCRIPT LATER
        playerState.maxJumps = 2;
        playerState.jumpsToConsume = 2;
        
        _rb.maxLinearVelocity = 1000f;
    }

    private void OnEnable()
    {
        _actions.MovementController.Enable();
        stateMachine.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _actions.MovementController.Disable();
        stateMachine.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(PlayerMovementState previousState, PlayerMovementState newState)
    {
        // Closing a window also reports a change, but the wallrun did not start again
        if (newState == PlayerMovementState.Wallrunning && !PlayerStateMachine.IsUIState(previousState))
        {
            _wallrunGraceTimer = wallrunGraceTime;
        }
    }

    /// <summary>Moves the player at once and stops all movement.</summary>
    public void Teleport(Vector3 position)
    {
        transform.position = position;
        _rb.position = position;
        _rb.linearVelocity = Vector3.zero;
        playerState.velocity = Vector3.zero;
        playerState.lastWallrunedWall = null;
        stateMachine.ChangeState(PlayerMovementState.Airborne);
    }

    private void Update()
    {
        // Block input when in UI state
        if (stateMachine.IsInUIState())
        {
            input = Vector2.zero;
            _jumpBufferTimer = 0f;
            _wallrunGraceTimer -= Time.deltaTime;
            return;
        }
        
        input = _actions.MovementController.Move.ReadValue<Vector2>();
        
        bool isJumpPressed = _actions.MovementController.Jump.ReadValue<float>() > 0.5f;
        if (isJumpPressed && !_wasJumpPressed)
        {
            _jumpBufferTimer = jumpBufferTime;
        }
        _wasJumpPressed = isJumpPressed;
        _jumpBufferTimer -= Time.deltaTime;
        _wallrunGraceTimer -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        // Gravity and deceleration work also in UI state, there is just no input then
        playerState.velocity = _rb.linearVelocity;
        HandleVerticalMovement();
        HandleHorizontalMovement();
        _rb.linearVelocity = playerState.velocity;
    }

    private void HandleVerticalMovement()
    {
        var state = stateMachine.GetMovementState();
        
        // GRAVITY
        if (state != PlayerMovementState.Grounded)
        {
            if (state == PlayerMovementState.Wallrunning && _wallrunGraceTimer > 0)
            {
                playerState.velocity.y = 0f;
            }
            // APPLY GRAVITY ONLY WHEN NOT WALLRUNING
            else
            {
                playerState.velocity.y -= gravityStrength * fallingAcceleration * Time.fixedDeltaTime;
                playerState.velocity.y = Mathf.Max(playerState.velocity.y, maxFallingSpeed);
            }
        }
        else
        {
            if (playerState.velocity.y <= 0f)
            {
                playerState.velocity.y = 0f; 
            } 
        }
        
        // JUMPING
        if (playerState.jumpsToConsume > 0 && _jumpBufferTimer > 0f)
        {
            if (state == PlayerMovementState.Wallrunning)
            {
                playerState.velocity.y = wallrunJumpBoost * JumpMultiplier;
                Vector2 wallNorm = new Vector2(playerState.currentWallrunNormalVector.x, playerState.currentWallrunNormalVector.z);
                playerState.velocity.x = wallNorm.x * JumpForce;
                playerState.velocity.z = wallNorm.y * JumpForce;

                stateMachine.ChangeState(PlayerMovementState.WallJumped);
                _wallrunGraceTimer = 0f;
            }
            else
            {
                playerState.velocity.y = JumpForce;
                stateMachine.ChangeState(PlayerMovementState.Airborne);
            }
            
            _jumpBufferTimer = 0f; 
            playerState.jumpsToConsume--;
            _groundChecker.NotifyJumped();
        }
    }
    
    private void HandleHorizontalMovement()
    {
        Vector3 forward = _camera.transform.forward;
        forward.y = 0;
        forward.Normalize();
        
        Vector3 right = _camera.transform.right;
        right.y = 0;
        right.Normalize();
        
        Vector3 wishDir = (forward * input.y + right * input.x).normalized;
        Vector2 wishDir2D = new Vector2(wishDir.x, wishDir.z);

        Vector2 currentHorizontalVel = new Vector2(playerState.velocity.x, playerState.velocity.z);
        
        var state = stateMachine.GetMovementState();
        
        if (state == PlayerMovementState.Grounded)
        {
            float currentAccel = (input != Vector2.zero) ? moveAcceleration : moveDeceleration;
            Vector2 targetHorizontalVel = wishDir2D * MaxVelocity;
            
            if (input != Vector2.zero && currentHorizontalVel.magnitude > 0.5f)
            {
                float dotProduct = Vector2.Dot(currentHorizontalVel.normalized, targetHorizontalVel.normalized);
                
                if (dotProduct < 0.9f)
                {
                    currentAccel *= 10f; 
                }
            }

            Vector2 newHorizontalVel = Vector2.MoveTowards(
                currentHorizontalVel, 
                targetHorizontalVel, 
                currentAccel * Time.fixedDeltaTime
            );
            
            playerState.velocity.x = newHorizontalVel.x;
            playerState.velocity.z = newHorizontalVel.y;
        }
        //WALL RUN
        else if (state == PlayerMovementState.Wallrunning)
        {
            //PROJECT VELOCITY VECTOR ONTO CONTACT PLANE
            Vector2 wallNorm = new Vector2(playerState.currentWallrunNormalVector.x, playerState.currentWallrunNormalVector.z);
            Vector2 projectedWish = wishDir2D - Vector2.Dot(wishDir2D,  wallNorm) * wallNorm;
            Vector2 wishVel = projectedWish.normalized * MaxVelocity;
            
            //APPLY VELOCITY
            playerState.velocity.x = wishVel.x;
            playerState.velocity.z = wishVel.y;
        }
        // AIR STRAFING (Airborne or WallJumped)
        else
        {
            float wishSpeed = input != Vector2.zero ? MaxVelocity : 0f; 
            float currentSpeedInWishDir = Vector2.Dot(currentHorizontalVel, wishDir2D);
            float addSpeed = wishSpeed - currentSpeedInWishDir;
            
            if (addSpeed > 0f)
            {
                float accelAmount = strafeAcceleration * Time.fixedDeltaTime;
                accelAmount = Mathf.Min(accelAmount, addSpeed);
                playerState.velocity.x += wishDir.x * accelAmount;
                playerState.velocity.z += wishDir.z * accelAmount;
            }
        }
    }
}