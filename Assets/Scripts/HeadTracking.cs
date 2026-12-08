using UnityEngine;
using UnityEngine.InputSystem;

public class HeadTracking : MonoBehaviour
{
    [Header("References")]
    public Transform head;

    [Header("Rotation Settings")]
    public Vector3 localRotationAxis = Vector3.right;

    public float maxAngle = 70f;
    public float smoothSpeed = 70f;

    private Quaternion initialRotation;

    void Start()
    {
        if (head != null)
        {
            initialRotation = head.localRotation;
        }
    }

    void LateUpdate()
    {
        if (head == null || Mouse.current == null)
            return;

        float mouseY = Mouse.current.position.ReadValue().y;

        float normalizedY = Mathf.Clamp01(
            mouseY / Screen.height
        );

        float angle = Mathf.Lerp(
            maxAngle,
            -maxAngle,
            normalizedY
        );

        Quaternion targetRotation =
            initialRotation *
            Quaternion.AngleAxis(
                angle,
                localRotationAxis.normalized
            );

        float interpolation = 1f - Mathf.Exp(
            -smoothSpeed * Time.deltaTime
        );

        head.localRotation = Quaternion.Slerp(
            head.localRotation,
            targetRotation,
            interpolation
        );
    }
}