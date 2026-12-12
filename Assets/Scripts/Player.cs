using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [Header("References")]
    private Transform characterTransform;
    [SerializeField] private Animator animator;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] public InputActionReference climbAction;
    [SerializeField] public InputActionReference crouchAction;

    [Header("Movement Modes")]
    public MovementMode movementMode = MovementMode.Walking;
    public ModeSettings[] modes;
    private float maxSpeed;
    private float gravity;
    private bool canMoveHorizontally;
    private bool canMoveVertically;

    private float turnSpeed = 720f;

    private static readonly int animSpeed = Animator.StringToHash("Speed");
    private static readonly int animMode = Animator.StringToHash("MovementMode");

    public CharacterController controller;
    private Vector2 velocity;
    private int facingDirection = 1;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (characterTransform == null && transform.childCount > 0)
        {
            characterTransform = transform.GetChild(0);
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        Vector2 moveInput = ReadMoveInput();
        ModeSettings activeSettings = GetActiveModeSettings();

        maxSpeed = activeSettings.maxSpeed;
        gravity = activeSettings.verticalGravity;
        canMoveHorizontally = activeSettings.canMoveHorizontally;
        canMoveVertically = activeSettings.canMoveVertically;

        UpdateFacingDirection(moveInput.x);
        UpdateHorizontalVelocity(moveInput.x);
        UpdateVerticalVelocity(deltaTime, moveInput.y);

        Vector3 motion = new Vector3(velocity.x, velocity.y, 0f) * deltaTime;
        controller.Move(motion);

        RotateCharacter(deltaTime);
        UpdateAnimator(deltaTime);

        if (crouchAction != null && crouchAction.action != null && crouchAction.action.triggered){
            
            if (movementMode == MovementMode.Crouching)
            {
                movementMode = MovementMode.Walking;
            }
            else
            {
                movementMode = MovementMode.Crouching;
            }
        }
    }

    // This method reads the movement input and returns it as a Vector2.
    private Vector2 ReadMoveInput()
    {
        if (moveAction == null || moveAction.action == null)
        {
            return Vector2.zero;
        }

        Vector2 rawInput = moveAction.action.ReadValue<Vector2>();

        float x = rawInput.x;
        float y = rawInput.y;

        return new Vector2(x, y);
    }

    // This method gets the active mode settings based on the current movement mode.
    private ModeSettings GetActiveModeSettings()
    {
        switch (movementMode)
        {
            case MovementMode.Crouching:
                return modes[1];
            case MovementMode.Climbing:
                return modes[2];
            case MovementMode.Swimming:
                return modes[3];
            default:
                return modes[0];
        }
    }

    // This method updates the horizontal velocity based on the current movement mode and input.
    private void UpdateHorizontalVelocity(float horizontalInput)
    {
        if (!canMoveHorizontally)
        {
            velocity.x = 0f;
            return;
        }
        float targetSpeed = horizontalInput * maxSpeed;
        velocity.x = targetSpeed;
    }

    // This method updates the vertical velocity based on the current movement mode and input.
    private void UpdateVerticalVelocity(float deltaTime, float verticalInput)
    {
        if (canMoveVertically)
        {
            float targetSpeed = verticalInput * maxSpeed;
            velocity.y = targetSpeed;
        }
        else if (controller.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * deltaTime;
    }

    // This method rotates the character to face the direction of movement.
    private void RotateCharacter(float deltaTime)
    {
        switch (movementMode)
        {
            case MovementMode.Crouching:
                Vector3 lookDirection = new Vector3(facingDirection, 0f, 0f);
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                characterTransform.rotation = Quaternion.RotateTowards(characterTransform.rotation, targetRotation, turnSpeed / 2 * deltaTime);
                return;
            case MovementMode.Climbing:
                lookDirection = new Vector3(0f, 0f, 1f);
                targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                characterTransform.rotation = Quaternion.RotateTowards(characterTransform.rotation, targetRotation, turnSpeed * deltaTime);
                return;
            case MovementMode.Swimming:
                lookDirection = new Vector3(facingDirection, 0f, 0f);
                targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                characterTransform.rotation = Quaternion.RotateTowards(characterTransform.rotation, targetRotation, turnSpeed / 3 * deltaTime);
                return;
            default:
                lookDirection = new Vector3(facingDirection, 0f, 0f);
                targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                characterTransform.rotation = Quaternion.RotateTowards(characterTransform.rotation, targetRotation, turnSpeed * deltaTime);
                return;
        }
    }

    // This method updates the facing direction based on the horizontal input.
    private void UpdateFacingDirection(float horizontalInput)
    {
        if (movementMode == MovementMode.Climbing)
        {
            return;
        }

        if (horizontalInput > 0f)
        {
            facingDirection = 1;
        }
        else if (horizontalInput < 0f)
        {
            facingDirection = -1;
        }
    }

    // This method updates the animator parameters based on the current movement speed and mode.
    private void UpdateAnimator(float deltaTime)
    {
        animator.SetFloat(animSpeed, Mathf.Clamp01(GetMovementSpeed() / maxSpeed), 0.1f, deltaTime);
        int mode = (int)movementMode;
        // Walking      =   0
        // Swimming     =   1
        // Climbing     =   2
        // Crouching    =   3
        animator.SetInteger(animMode, mode);
    }

    // This method calculates the movement speed based on the current movement mode and velocity.
    private float GetMovementSpeed()
    {
        switch (movementMode)
        {
            case MovementMode.Crouching:
                return Mathf.Abs(velocity.x);
            case MovementMode.Climbing:
                return Mathf.Abs(velocity.y);
            case MovementMode.Swimming:
                return velocity.magnitude;
            default:
                return Mathf.Abs(velocity.x);
        }
    }
}