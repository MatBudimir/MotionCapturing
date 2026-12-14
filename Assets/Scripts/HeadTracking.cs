using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class AimTracking : MonoBehaviour
{
    [Serializable]
    public struct ArmTarget
    {
        public Transform bone;
        public Vector3 localRotationAxis;
        public float angleMultiplier;
    }

    [Header("References")]
    [SerializeField] private Transform head;
    [SerializeField] private ArmTarget[] arms;

    [Header("Rotation Settings")]
    [SerializeField] private Vector3 headLocalRotationAxis = Vector3.right;
    [SerializeField] private float maxAngle = 70f;
    [SerializeField] private float smoothSpeed = 15f;
    [SerializeField] private float deadzoneDegrees = 0.05f;

    private Quaternion headInitialRotation;
    private Quaternion[] armInitialRotations;
    private float smoothedAngle;

    private void Awake()
    {
        if (head != null)
        {
            headInitialRotation = head.localRotation;
        }

        if (arms != null)
        {
            armInitialRotations = new Quaternion[arms.Length];
            for (int i = 0; i < arms.Length; i++)
            {
                if (arms[i].bone != null)
                {
                    armInitialRotations[i] = arms[i].bone.localRotation;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (Mouse.current == null || Screen.height <= 0)
            return;

        float mouseY = Mouse.current.position.ReadValue().y;
        float normalizedY = Mathf.Clamp01(mouseY / Screen.height);
        float targetAngle = Mathf.Lerp(maxAngle, -maxAngle, normalizedY);

        if (Mathf.Abs(targetAngle - smoothedAngle) < deadzoneDegrees)
        {
            targetAngle = smoothedAngle;
        }

        float interpolation = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        smoothedAngle = Mathf.Lerp(smoothedAngle, targetAngle, interpolation);

        if (head != null)
        {
            Quaternion headOffset = Quaternion.AngleAxis(smoothedAngle, headLocalRotationAxis.normalized);
            Quaternion targetHead = headInitialRotation * headOffset;
            head.localRotation = Quaternion.Slerp(head.localRotation, targetHead, interpolation);
        }

        if (arms == null || armInitialRotations == null)
            return;

        int count = Mathf.Min(arms.Length, armInitialRotations.Length);
        for (int i = 0; i < count; i++)
        {
            ArmTarget arm = arms[i];
            if (arm.bone == null)
                continue;

            Vector3 axis = arm.localRotationAxis.sqrMagnitude > 0.0001f
                ? arm.localRotationAxis.normalized
                : Vector3.right;

            float mult = Math.Abs(arm.angleMultiplier) > 0.0001f
                ? arm.angleMultiplier
                : 1f;

            Quaternion armOffset = Quaternion.AngleAxis(smoothedAngle * mult, axis);
            Quaternion targetArm = armInitialRotations[i] * armOffset;
            arm.bone.localRotation = Quaternion.Slerp(arm.bone.localRotation, targetArm, interpolation);
        }
    }
}