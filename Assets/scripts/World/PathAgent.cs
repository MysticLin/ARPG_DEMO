using System.Collections.Generic;
using UnityEngine;

public class PathAgent : MonoBehaviour
{
    public PathfindingService pathfinding;
    public int elevationLevel;
    public float speed = 2f;
    public float arriveDistance = 0.1f;
    public float repathDistance = 0.5f;
    private readonly List<Vector2> path = new();
    private int pathIndex;
    private Vector2 destination;
    private float speedMultiplier = 1f;
    private Rigidbody2D rb;
    public bool HasPath=>path.Count > 0&&pathIndex<path.Count;
    public Vector2 currentDirection { get; private set; }
    private void Awake()
    {
        rb=GetComponent<Rigidbody2D>();
        if (pathfinding == null)
            pathfinding = FindObjectOfType<PathfindingService>(true);
    }
    public bool TrySetDestination(Vector2 target)
    {
        if (pathfinding == null)
            return false;

        if (HasPath &&
            (target - destination).sqrMagnitude <
            repathDistance * repathDistance)
            return true;

        GridPathfinder2D finder =
            pathfinding.GetPathfinder(elevationLevel);

        if (finder == null)
            return false;

        destination = target;

        if (!finder.TryFindPath(transform.position, target, path))
        {
            Stop();
            return false;
        }

        pathIndex = 0;
        return true;
    }

    public void SetDestination(Vector2 target)
    {
        TrySetDestination(target);
    }
    public void Stop()
    {
        path.Clear();
        pathIndex = 0;
        currentDirection = Vector2.zero;
        if (rb != null) rb.velocity = Vector2.zero;
    }
    public void SetSpeedMultiplier(float value)
    {
        speedMultiplier = Mathf.Max(0.1f, value);
    }
    private void FixedUpdate()
    {
        if (rb == null || !HasPath) return;
        Vector2 position=transform.position;
        Vector2 target = path[pathIndex];
        Vector2 direction=target - position;
        if (direction.sqrMagnitude <= arriveDistance * arriveDistance)
        {
            pathIndex++;
            if (!HasPath)
            {
                rb.velocity = Vector2.zero;
                return;
            }
            target=path[pathIndex];
            direction=target - position;
        }
        direction.Normalize();
        currentDirection=direction;
        rb.velocity=direction*speed*speedMultiplier;
    }
}
