using UnityEngine;

public class Ladder : MonoBehaviour
{
    private Player player;
    private bool isPlayerInArea = false;

    private void Update()
    {
        if (player == null)
            return;

        if (isPlayerInArea && player.climbAction.action.triggered)
        {

            if (player != null)
            {
                if (player.movementMode == MovementMode.Climbing && player.controller.isGrounded)
                {
                    player.movementMode = MovementMode.Walking;
            }
                else
                {
                    player.movementMode = MovementMode.Climbing;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        player = other.GetComponent<Player>();
        isPlayerInArea = player != null;
    }

    private void OnTriggerExit(Collider other)
    {
        isPlayerInArea = false;
        if (player != null)
        {
            player.movementMode = MovementMode.Walking;
        }
        player = null;
    }
}
