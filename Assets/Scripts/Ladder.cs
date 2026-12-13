using UnityEngine;

public class Ladder : MonoBehaviour
{
    private Player player;
    private bool isPlayerInArea = false;

    private void Update()
    {
        if (player == null || !isPlayerInArea)
            return;

        if (player.climbAction.action.triggered)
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

    private void OnTriggerEnter(Collider other)
    {
        Player p = other.GetComponent<Player>();
        if (p == null)
            return;

        player = p;
        isPlayerInArea = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (player == null || other.GetComponent<Player>() != player)
            return;

        // Nur zurücksetzen, wenn der Spieler gerade klettert (nicht beim Schwimmen)
        if (player.movementMode == MovementMode.Climbing)
            player.movementMode = MovementMode.Walking;

        isPlayerInArea = false;
        player = null;
    }
}