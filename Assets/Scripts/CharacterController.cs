
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform character;
    [SerializeField] private Animator animator;
    [SerializeField] private InputActionReference moveAction;

    [Header("Animation")]
    [SerializeField] private bool normalizeSpeedToMaxMoveSpeed = true;
    [SerializeField] private float speedDampTime = 0.08f;

    [Header("Horizontal Movement")]
    [SerializeField] private float maxSpeed = 8f;
    [SerializeField] private float groundAcceleration = 60f;
    [SerializeField] private float groundDeceleration = 70f;
    [SerializeField] private float airAcceleration = 35f;
    [SerializeField] private float airDeceleration = 20f;
    [SerializeField] private float turnSpeed = 720f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -28f;
    [SerializeField] private float groundedStickForce = -2f;

    private CharacterController controller;
    private int Speed;
    private float currentSpeed;
    private float verticalVelocity;
    private int facing = 1;
    public MovementMode movementMode = MovementMode.Walking;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (character == null && transform.childCount > 0)
        {
            character = transform.GetChild(0);
        }

        if (animator == null && character != null)
        {
            animator = character.GetComponentInChildren<Animator>();
        }

        Speed = Animator.StringToHash("Speed");
    }

    private void OnEnable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Disable();
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float rawInput = ReadLaneInput();

        UpdateFacing(rawInput);
        UpdateHorizontalMovement(dt, rawInput);
        UpdateVerticalMovement(dt);
        ApplyMotion(dt);
        UpdateVisualFacing(dt);
        UpdateAnimator(dt);
    }

    private float ReadLaneInput()
    {
        if (moveAction == null || moveAction.action == null)
        {
            return 0f;
        }

        Vector2 input = moveAction.action.ReadValue<Vector2>();
        float axisValue = Mathf.Clamp(input.x, -1f, 1f);

        return Mathf.Abs(axisValue) > 0.1f ? axisValue : 0f;
    }

    private void UpdateFacing(float rawInput)
    {
        if (Mathf.Abs(rawInput) > 0f)
        {
            facing = rawInput > 0f ? 1 : -1;
        }
    }

    private void UpdateHorizontalMovement(float dt, float rawInput)
    {
        float targetSpeed = rawInput * maxSpeed;

        bool isAccelerating =
            (Mathf.Abs(targetSpeed) > 0.01f &&
             Mathf.Sign(targetSpeed) == Mathf.Sign(currentSpeed)) ||
            Mathf.Abs(currentSpeed) < 0.01f;

        float rate;

        if (controller.isGrounded)
        {
            rate = isAccelerating ? groundAcceleration : groundDeceleration;
        }
        else
        {
            rate = isAccelerating ? airAcceleration : airDeceleration;
        }

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            rate * dt
        );
    }

    private void UpdateVerticalMovement(float dt)
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = groundedStickForce;
        }

        verticalVelocity += gravity * dt;
    }

    private void ApplyMotion(float dt)
    {
        Vector3 horizontalVelocity = new Vector3(
            currentSpeed,
            0f,
            0f
        );

        Vector3 verticalMotion = Vector3.up * verticalVelocity;

        controller.Move(
            (horizontalVelocity + verticalMotion) * dt
        );
    }

    private void UpdateVisualFacing(float dt)
    {
        if (character == null)
        {
            return;
        }

        Vector3 targetForward = new Vector3(
            facing,
            0f,
            0f
        );

        Quaternion targetRotation = Quaternion.LookRotation(
            targetForward,
            Vector3.up
        );

        character.rotation = Quaternion.RotateTowards(
            character.rotation,
            targetRotation,
            turnSpeed * dt
        );
    }

    private void UpdateAnimator(float dt)
    {
        if (animator == null)
        {
            return;
        }

        float absSpeed = Mathf.Abs(currentSpeed);

        float animSpeed = normalizeSpeedToMaxMoveSpeed && maxSpeed > 0.001f
            ? Mathf.Clamp01(absSpeed / maxSpeed)
            : absSpeed;

        if (absSpeed < 0.05f && speedDampTime <= 0f)
        {
            animSpeed = 0f;
        }

        if (speedDampTime > 0f)
        {
            animator.SetFloat(
                Speed,
                animSpeed,
                speedDampTime,
                dt
            );
        }
        else
        {
            animator.SetFloat(Speed, animSpeed);
        }
    }
}
