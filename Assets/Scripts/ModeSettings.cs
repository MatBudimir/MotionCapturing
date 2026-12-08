using UnityEngine;

[CreateAssetMenu(fileName = "ModeSettings", menuName = "Scriptable Objects/ModeSettings")]
public class ModeSettings : ScriptableObject
{
    public float maxSpeed;
    public float verticalGravity;
    public bool canMoveHorizontally;
    public bool canMoveVertically;
}