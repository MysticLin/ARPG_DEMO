using System.Collections.Generic;
using UnityEngine;

public class PathTest : MonoBehaviour
{
    public GridPathfinder2D pathfinder;
    public Transform target;
    private readonly List<Vector2> path = new();
    private void Update()
    {
        if (pathfinder == null || target == null) return;
        bool ok = pathfinder.TryFindPath(transform.position, target.position, path);
        if (!ok)
        {
            Debug.Log("No Path");
            return;
        }
        for(int i = 0; i < path.Count; i++)
        {
            Vector2 a = i == 0 ? (Vector2)transform.position : path[i - 1];
            Debug.DrawLine(a, path[i],Color.green);
        }
        Debug.Log("Path points: " + path.Count);
    }
}
