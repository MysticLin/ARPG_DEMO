using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridPathfinder2D : MonoBehaviour
{
    [SerializeField] private Tilemap[] walkable;
    [SerializeField] private Tilemap[] obstacles;
    private static readonly Vector3Int[] Directions =
    {
        Vector3Int.left,
        Vector3Int.right,
        Vector3Int.up,
        Vector3Int.down,
        new Vector3Int(-1, 1, 0),
        new Vector3Int(1, 1, 0),
        new Vector3Int(-1, -1, 0),
        new Vector3Int(1, -1, 0),
    };
    public bool TryFindPath(Vector2 from,Vector2 to,List<Vector2> path)
    {
        path.Clear();
        if(walkable==null||walkable.Length==0)
            return false;
        Tilemap reference=walkable[0];
        Vector3Int start=reference.WorldToCell(from);
        Vector3Int goal=reference.WorldToCell(to);
        if(!CanWalk(start)||!CanWalk(goal))
            return false;
        if (start == goal)
        {
            path.Add(to);
            return true;  
        }
        var open = new List<Vector3Int> { start };
        var cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        var cost = new Dictionary<Vector3Int, int> { [start]=0 };
        while (open.Count > 0)
        {
            int bestIndex = 0;
            int bestScore = cost[open[0]] + Distance(open[0], goal);
            for(int i = 1; i < open.Count; i++)
            {
                int score = cost[open[i]] + Distance(open[i], goal);
                if (score < bestScore)
                {
                    bestIndex = i;
                    bestScore= score;
                }
            }
            Vector3Int current = open[bestIndex];
            open.RemoveAt(bestIndex);
            if (current == goal)
            {
                for(Vector3Int cell = goal; cell != start; cell = cameFrom[cell])
                {
                    path.Add(reference.GetCellCenterWorld(cell));
                }
                path.Reverse();
                path[path.Count - 1] = to;
                return true;
            }
            foreach(Vector3Int direction in Directions)
            {
                Vector3Int next = current + direction;
                if (!CanWalk(next)) continue;
                if (direction.x != 0 && direction.y != 0)
                {
                    Vector3Int sideA =
                        current + new Vector3Int(direction.x, 0, 0);
                    Vector3Int sideB =
                        current + new Vector3Int(0, direction.y, 0);
                    if (!CanWalk(sideA) || !CanWalk(sideB))
                        continue;
                }
                int nextCost = cost[current] + 1;
                if (cost.TryGetValue(next, out int oldCost) && nextCost >= oldCost) continue;
                cost[next] = nextCost;
                cameFrom[next] = current;
                if(!open.Contains(next))open.Add(next);
            }
        }
        return false;
    }
    private bool CanWalk(Vector3Int cell)
    {
        return HasAnyTile(walkable,cell)&&!HasAnyTile(obstacles,cell);
    }
    private static bool HasAnyTile(Tilemap[] maps,Vector3Int cell)
    {
        if (maps == null) return false;
        foreach(Tilemap map in maps)
        {
            if(map!=null&&map.HasTile(cell))
                return true;
        }
        return false;
    }
    private static int Distance(Vector3Int a,Vector3Int b)
    {
        // 直走和斜走都花 1 步，启发式必须用切比雪夫距离。
        return Mathf.Max(
            Mathf.Abs(a.x - b.x),
            Mathf.Abs(a.y - b.y));
    }
}
