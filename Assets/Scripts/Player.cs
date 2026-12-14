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
    [SerializeField] public InputActionReference gunAction;
    [SerializeField] private GameObject gunMesh;

    [Header("Movement Modes")]
    public MovementMode movementMode = MovementMode.Walking;
    public ModeSettings[] modes;
    private float maxSpeed;
    private float gravity;
    private bool canMoveHorizontally;
    private bool canMoveVertically;

    [Header("Cannonball")]
    [SerializeField] private LayerMask waterLayer;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float fallThreshold = -3f;
    [SerializeField] private float waterCheckDistance = 50f;
    [SerializeField] private float groundCheckDistance = 1f;

    [Header("Swimming")]
    [SerializeField] private float surfaceOffset = 1.2f; // wie tief der Pivot unter der Oberfl�che schwimmt
    [SerializeField] private float settleSpeed = 5f;      // wie schnell er sich auf Schwimmh�he einpendelt
    [SerializeField] private float splashDrag = 15f;      // wie schnell der Eintauchschwung abgebremst wird
    [SerializeField] private float buoyancySpeed = 1.5f;  // wie schnell er von selbst nach oben treibt
    [SerializeField] private float swimTilt = 15f;        // Neigung im Wasser in Grad, Kopf h�her als Beine

    private float splashVelocity;

    private float turnSpeed = 720f;

    private static readonly int animSpeed = Animator.StringToHash("Speed");
    private static readonly int animMode = Animator.StringToHash("MovementMode");
    private static readonly int animCannonball = Animator.StringToHash("Cannonball");
    private static readonly int animGun = Animator.StringToHash("Gun");

    public CharacterController controller;
    private Vector2 velocity;
    private int facingDirection = 1;

    private Water currentWater;
    private bool isCannonballing;
    private bool isHoldingGun;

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
        UpdateCannonball();
        UpdateGun();
        UpdateAnimator(deltaTime);

        // Ducken nur an Land erlauben, nicht beim Klettern oder Schwimmen
        bool canToggleCrouch = movementMode == MovementMode.Walking || movementMode == MovementMode.Crouching;

        if (canToggleCrouch && crouchAction != null && crouchAction.action != null && crouchAction.action.triggered)
        {
            HandleCrouch();
        }
    }

    public void HandleCrouch()
    {
        if (movementMode == MovementMode.Crouching && IsGroundAbove() == true)
        {
            movementMode = MovementMode.Walking;
            controller.height = 4;
            controller.center = new Vector3(0f, 1f, 0f);
        }
        else
        {
            movementMode = MovementMode.Crouching;
            controller.height = 2;
            controller.center = new Vector3(0f, 0f, 0f);
        }
    }


    public void UpdateGun()
    {
        bool canHoldGun = movementMode == MovementMode.Walking || movementMode == MovementMode.Crouching;

        if (canHoldGun && isHoldingGun == false && gunAction.action.triggered)
        {
            isHoldingGun = true;
            gunMesh.SetActive(true);

        }
        else if (canHoldGun && isHoldingGun == true && gunAction.action.triggered)
        {
            isHoldingGun = false;
            gunMesh.SetActive(false);
        }

        if (!canHoldGun)
        {
            isHoldingGun = false;
            gunMesh.SetActive(false);
        }
    }

    // This method is called by Water when the player enters a water trigger.
    public void EnterWater(Water water)
    {
        currentWater = water;
        movementMode = MovementMode.Swimming;
        splashVelocity = Mathf.Min(velocity.y, 0f); // Fallschwung mitnehmen
    }

    // This method is called by Water when the player leaves a water trigger.
    public void ExitWater(Water water)
    {
        if (currentWater != water)
            return;

        currentWater = null;

        // Nur zur�cksetzen, wenn wir noch schwimmen (z.B. nicht, wenn wir per Leiter rausklettern)
        if (movementMode == MovementMode.Swimming)
            movementMode = MovementMode.Walking;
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
            velocity.y = verticalInput * maxSpeed;

            if (movementMode == MovementMode.Swimming)
            {
                velocity.y += splashVelocity + buoyancySpeed;
                splashVelocity = Mathf.MoveTowards(splashVelocity, 0f, splashDrag * deltaTime);
            }
        }
        else if (controller.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * deltaTime;

        // Weich auf Schwimmh�he einpendeln, nicht dar�ber hinaus
        if (movementMode == MovementMode.Swimming && currentWater != null)
        {
            float floatLevel = currentWater.SurfaceY - surfaceOffset;
            float maxUpSpeed = (floatLevel - transform.position.y) * settleSpeed;
            velocity.y = Mathf.Min(velocity.y, maxUpSpeed);
        }
    }

    // This method decides whether the player is falling into water (cannonball).
    private void UpdateCannonball()
    {
        if (movementMode == MovementMode.Swimming ||
            movementMode == MovementMode.Climbing ||
            controller.isGrounded)
        {
            isCannonballing = false;
            return;
        }

        if (isCannonballing || velocity.y >= fallThreshold)
            return;

        isCannonballing = IsWaterBelow();
    }

    // This method checks if there is water below the player with no ground in between.
    private bool IsWaterBelow()
    {
        Vector3 origin = transform.position;

        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit waterHit,
                waterCheckDistance, waterLayer, QueryTriggerInteraction.Collide))
            return false;

        // Liegt Boden zwischen Spieler und Wasser? Dann keine Cannonball.
        bool groundInBetween = Physics.Raycast(origin, Vector3.down,
            waterHit.distance, groundLayer, QueryTriggerInteraction.Ignore);

        return !groundInBetween;
    }

    private bool IsGroundAbove()
    {
        Vector3 origin = transform.position;

        return !Physics.Raycast(origin, Vector3.up, groundCheckDistance, groundLayer, QueryTriggerInteraction.Ignore);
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

                // Beim Abtauchen Kopf nach unten, sonst Kopf nach oben
                float tilt = velocity.y < -0.5f ? -swimTilt : swimTilt;

                targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up)
                               * Quaternion.Euler(-tilt, 0f, 0f);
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
        animator.SetBool(animCannonball, isCannonballing);
        animator.SetBool(animGun, isHoldingGun);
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