using UnityEngine;

public class Elevation_Exit : MonoBehaviour
{
    public Collider2D[] mountainColliders;
    public Collider2D[] boundaryColliders;
    public int level = 0;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player"))
            return;

        Player_Move player = collision.GetComponentInParent<Player_Move>();
        if (player == null)
            return;

        Elevation_Entry.SetColliders(mountainColliders, true);
        Elevation_Entry.SetColliders(boundaryColliders, false);
        player.SetElevation(level);
    }
}
