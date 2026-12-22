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
    [Tooltip("Longest wallrun in seconds.")]
    [SerializeField] private float wallrunDuration = 1.5f;
    [Tooltip("Slowest speed along the wall that starts a wallrun.")]
    [SerializeField] private float wallrunMinSpeed = 10f;
    [Tooltip("Fastest climbing speed kept when a wallrun starts.")]
    [SerializeField] private float wallrunMaxRise = 4f;
    [Tooltip("Gravity at the end of a wallrun, it grows from zero.")]
    [SerializeField] private float wallrunEndGravity = 20f;
    [SerializeField] private float wallrunJumpBoost = 5.0f;

    [Header("Gameobject references")]
    [SerializeField] private PlayerState playerState;
    [SerializeField] private PlayerStateMachine stateMachine;
    [SerializeField] private Camera _camera;
    [SerializeField] private GroundChecker _groundChecker;
    
    // Direction of flight and of the camera against the wall, 0.5 means at most 60 degrees
    private const float MinAlongWall = 0.5f;
    private const float WallGrip = 1f;

    private Rigidbody _rb;
    private WallrunChecker _wallrunChecker;
    private InputSystem_Actions _actions;
    private Vector2 input;
    
    //buffers and timers
    private float _jumpBufferTimer;
    private bool _wasJumpPressed;
    private float _wallrunTime;
    private float _wallrunSpeed;
    private Vector3 _wallrunDirection;

    // Set by perks
    public float SpeedMultiplier { get; set; } = 1f;
    public float JumpMultiplier { get; set; } = 1f;

    private float MaxVelocity => maxVelocity * SpeedMultiplier;
    private float JumpForce => jumpForce * JumpMultiplier;
    
    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _wallrunChecker = GetComponent<WallrunChecker>();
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
    }

    private void OnDisable()
    {
        _actions.MovementController.Disable();
    }

    /// <summary>Moves the player at once and stops all movement.</summary>
    public void Teleport(Vector3 position)
    {
        transform.position = position;
        _rb.position = position;
        _rb.linearVelocity = Vector3.zero;
        playerState.velocity = Vector3.zero;
        playerState.LastWall = null;
        stateMachine.ChangeState(PlayerMovementState.Airborne);
    }

    private void Update()
    {
        // Block input when in UI state
        if (stateMachine.IsInUIState())
        {
            input = Vector2.zero;
            _jumpBufferTimer = 0f;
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
    }

    private void FixedUpdate()
    {
        // Gravity and deceleration work also in UI state, there is just no input then
        Vector3 velocityBeforeCollisions = playerState.velocity;
        playerState.velocity = _rb.linearVelocity;
        HandleWallrun(velocityBeforeCollisions);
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
            if (state == PlayerMovementState.Wallrunning)
            {
                // Almost no gravity at first, the pull down comes at the end
                float progress = _wallrunTime / wallrunDuration;
                playerState.velocity.y -= wallrunEndGravity * progress * progress * Time.fixedDeltaTime;
            }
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
                // Away from the wall, the speed along it stays
                Vector3 horizontal = _wallrunDirection * _wallrunSpeed + playerState.LastWall.Value.Normal * JumpForce;
                playerState.velocity.x = horizontal.x;
                playerState.velocity.z = horizontal.z;

                stateMachine.ChangeState(PlayerMovementState.WallJumped);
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
    
    private void HandleWallrun(Vector3 velocityBeforeCollisions)
    {
        var state = stateMachine.GetMovementState();
        if (state == PlayerMovementState.Wallrunning)
        {
            if (!TryContinueWallrun()) stateMachine.ChangeState(PlayerMovementState.Airborne);
        }
        else if (state != PlayerMovementState.Grounded)
        {
            TryStartWallrun(velocityBeforeCollisions);
        }
    }

    // The collision has already stopped the movement into the wall, so the angle is checked with the velocity from before
    private void TryStartWallrun(Vector3 velocityBeforeCollisions)
    {
        if (input.y <= 0.5f) return;

        Vector3 wishDir = GetWishDirection();
        Vector3 flight = Vector3.ProjectOnPlane(velocityBeforeCollisions, Vector3.up);

        foreach (WallSurface wall in _wallrunChecker.GetTouchedWalls())
        {
            if (playerState.LastWall.HasValue && playerState.LastWall.Value.IsSameAs(wall)) continue;

            Vector3 along = Vector3.ProjectOnPlane(flight, wall.Normal);
            float speed = along.magnitude;
            if (speed < wallrunMinSpeed || speed < flight.magnitude * MinAlongWall) continue;
            if (Vector3.Dot(wishDir, along / speed) < MinAlongWall) continue;
            if (!_wallrunChecker.IsHighEnough()) return;

            _wallrunTime = 0f;
            _wallrunSpeed = speed;
            _wallrunDirection = along / speed;
            playerState.LastWall = wall;
            playerState.jumpsToConsume = playerState.maxJumps;
            playerState.velocity.y = Mathf.Clamp(playerState.velocity.y, 0f, wallrunMaxRise);
            stateMachine.ChangeState(PlayerMovementState.Wallrunning);
            return;
        }
    }

    private bool TryContinueWallrun()
    {
        _wallrunTime += Time.fixedDeltaTime;
        if (_wallrunTime > wallrunDuration || input.y <= 0.5f) return false;

        // Something stopped the player
        if (Vector3.Dot(playerState.velocity, _wallrunDirection) < wallrunMinSpeed * 0.5f) return false;

        if (!_wallrunChecker.TryFollow(playerState.LastWall.Value, out WallSurface wall)) return false;

        // Turning away from the wall or back
        Vector3 wishDir = GetWishDirection();
        if (Vector3.Dot(wishDir, wall.Normal) > 0.5f || Vector3.Dot(wishDir, _wallrunDirection) < -0.2f) return false;

        playerState.LastWall = wall;
        _wallrunDirection = Vector3.ProjectOnPlane(_wallrunDirection, wall.Normal).normalized;
        return true;
    }

    private Vector3 GetWishDirection()
    {
        Vector3 forward = _camera.transform.forward;
        forward.y = 0;
        forward.Normalize();
        
        Vector3 right = _camera.transform.right;
        right.y = 0;
        right.Normalize();
        
        return (forward * input.y + right * input.x).normalized;
    }

    private void HandleHorizontalMovement()
    {
        Vector3 wishDir = GetWishDirection();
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
            // The speed from before the wallrun, a bit towards the wall to stay on it
            Vector3 velocity = _wallrunDirection * _wallrunSpeed - playerState.LastWall.Value.Normal * WallGrip;
            playerState.velocity.x = velocity.x;
            playerState.velocity.z = velocity.z;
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