using UnityEngine;

public class PathfindingService : MonoBehaviour
{
    [SerializeField] private GridPathfinder2D level0;
    [SerializeField] private GridPathfinder2D level1;
    public GridPathfinder2D GetPathfinder(int elevationLevel)
    {
        if (elevationLevel <= 0)
            return level0;
        return level1!=null?level1 : level0;
    }
}
