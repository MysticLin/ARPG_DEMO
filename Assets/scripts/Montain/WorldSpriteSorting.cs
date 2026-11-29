using UnityEngine;
using UnityEngine.Rendering;

// Keeps an actor's sprite parts together while comparing its feet with other actors.
internal sealed class WorldSpriteSorting
{
    private const int OrdersPerUnit = 32;
    private static readonly int GroundLayer = SortingLayer.NameToID("Characters");
    private static readonly int UpperLayer = SortingLayer.NameToID("UpperCharacters");

    private readonly Transform root;
    private readonly SortingGroup group;
    private readonly SpriteRenderer sprite;
    private readonly float footOffset;

    public WorldSpriteSorting(Transform root, SpriteRenderer[] sprites)
    {
        this.root = root;
        group = root.GetComponent<SortingGroup>();

        float lowestVisiblePoint = float.PositiveInfinity;
        int spriteCount = 0;
        foreach (SpriteRenderer renderer in sprites)
        {
            if (renderer == null)
                continue;

            sprite ??= renderer;
            spriteCount++;
            if (renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sprite != null)
                lowestVisiblePoint = Mathf.Min(lowestVisiblePoint, renderer.bounds.min.y);
        }

        if (group == null && spriteCount > 1)
            group = root.gameObject.AddComponent<SortingGroup>();

        // Capture the foot offset once so attack and movement frames do not change depth.
        footOffset = float.IsPositiveInfinity(lowestVisiblePoint) ? 0f : lowestVisiblePoint - root.position.y;
        foreach (Collider2D collider in root.GetComponents<Collider2D>())
        {
            if (collider.isTrigger || !collider.enabled)
                continue;

            footOffset = collider.bounds.min.y - root.position.y;
            break;
        }
    }

    public void Apply(int elevation)
    {
        float feetY = root.position.y + footOffset;
        if (group == null)
        {
            ApplySprite(sprite, elevation, feetY);
            return;
        }

        int layer = GetLayer(elevation);
        int order = GetOrder(feetY);
        if (group.sortingLayerID != layer)
            group.sortingLayerID = layer;
        if (group.sortingOrder != order)
            group.sortingOrder = order;
    }

    public static void ApplySprite(SpriteRenderer renderer, int elevation, float worldY)
    {
        if (renderer == null)
            return;

        int layer = GetLayer(elevation);
        int order = GetOrder(worldY);
        if (renderer.sortingLayerID != layer)
            renderer.sortingLayerID = layer;
        if (renderer.sortingOrder != order)
            renderer.sortingOrder = order;
    }

    private static int GetLayer(int elevation) => elevation > 0 ? UpperLayer : GroundLayer;

    private static int GetOrder(float worldY)
    {
        return Mathf.Clamp(Mathf.RoundToInt(-worldY * OrdersPerUnit), short.MinValue, short.MaxValue);
    }
}
