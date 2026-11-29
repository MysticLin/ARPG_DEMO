using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PathAgentTest : MonoBehaviour
{
    public PathAgent agent;
    public Transform target;

    private Vector2 lastTarget;

    private void Start()
    {
        if (agent == null || target == null)
            return;

        lastTarget = target.position;
        agent.SetDestination(lastTarget);

        Debug.Log("Start path, hasPath = " + agent.HasPath);
    }

    private void Update()
    {
        if (agent == null || target == null)
            return;

        Vector2 currentTarget = target.position;

        // 目标移动超过 0.5 格再重新寻路
        if ((currentTarget - lastTarget).sqrMagnitude > 0.25f)
        {
            lastTarget = currentTarget;
            agent.SetDestination(currentTarget);

            Debug.Log("Repath, hasPath = " + agent.HasPath);
        }
    }
}
