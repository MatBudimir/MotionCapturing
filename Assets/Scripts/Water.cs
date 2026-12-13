using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Water : MonoBehaviour
{
    private BoxCollider waterCollider;

    // H�he der Wasseroberfl�che in Weltkoordinaten
    public float SurfaceY => waterCollider.bounds.max.y;

    private void Awake()
    {
        waterCollider = GetComponent<BoxCollider>();
        waterCollider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Player player = other.GetComponent<Player>();
        if (player != null)
            player.EnterWater(this);
    }

    private void OnTriggerExit(Collider other)
    {
        Player player = other.GetComponent<Player>();
        if (player != null)
            player.ExitWater(this);
    }

    // Zeigt den Wasserbereich im Editor immer als blauen Kasten an
    // private void OnDrawGizmos()
    // {
    //     BoxCollider box = GetComponent<BoxCollider>();
    //     if (box == null)
    //         return;

    //     Gizmos.color = new Color(0f, 0.5f, 1f, 0.3f);
    //     Gizmos.matrix = transform.localToWorldMatrix;
    //     Gizmos.DrawCube(box.center, box.size);
    // }
}