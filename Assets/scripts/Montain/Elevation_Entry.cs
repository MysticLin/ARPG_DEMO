using UnityEngine;
using UnityEngine.SceneManagement;

public class Elevation_Entry : MonoBehaviour
{
    public Collider2D[] mountainColliders;
    public Collider2D[] boundaryColliders;
    public int level = 1;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player"))
            return;

        Player_Move player = collision.GetComponentInParent<Player_Move>();
        if (player != null)
            ApplyTo(player);
    }

    private void ApplyTo(Player_Move player)
    {
        ApplyTerrain(true);
        player.SetElevation(level);
    }

    public static void Restore(Player_Move player, int elevation)
    {
        Scene scene = SceneManager.GetActiveScene();
        Elevation_Entry elevatedArea = null;
        foreach (Elevation_Entry entry in FindObjectsOfType<Elevation_Entry>())
        {
            if (entry.gameObject.scene != scene)
                continue;

            entry.ApplyTerrain(false);
            if (elevation > 0 && entry.level == elevation)
                elevatedArea = entry;
        }

        if (elevatedArea != null)
            elevatedArea.ApplyTo(player);
        else
            player.SetElevation(0);
    }

    private void ApplyTerrain(bool elevated)
    {
        SetColliders(mountainColliders, !elevated);
        SetColliders(boundaryColliders, elevated);
    }

    internal static void SetColliders(Collider2D[] colliders, bool enabled)
    {
        if (colliders == null)
            return;

        foreach (Collider2D collider in colliders)
        {
            if (collider != null)
                collider.enabled = enabled;
        }
    }
}
