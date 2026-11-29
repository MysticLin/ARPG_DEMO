using System.Collections.Generic;
using UnityEngine;

public class NPC_Flee : MonoBehaviour
{
    public NPCManager manager;
    public PathAgent pathAgent;
    public Animator anim;
    public float dangerRange;
    public float safeDistance;
    public Transform[] safePoints;
    private bool wasMoving;
    private Transform currentThreat;

    private void Awake()
    {
        if (manager == null)
            manager = GetComponent<NPCManager>();
        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();
        if (pathAgent == null)
            pathAgent = gameObject.AddComponent<PathAgent>();
        if(anim==null)
            anim =GetComponentInChildren<Animator>();
        if (anim == null && manager != null)
            anim = manager.anim;

    }

    private void OnDisable()
    {
        if (pathAgent != null)
            pathAgent.Stop();
    }

    private void Update()
    {
        if (manager == null ||
            pathAgent == null ||
            !manager.IsInitialized)
            return;
        if (manager.currentState == NPCState.Talk)
            return;
        currentThreat = FindNearestEnemy();
        if (currentThreat == null)
        {
            if (manager.currentState == NPCState.Flee)
                manager.SwitchState(manager.defaultState);
            return;
        }
        float distance = Vector2.Distance(
            transform.position,
            currentThreat.position);
        if (distance < dangerRange)
        {
            if (manager.currentState != NPCState.Flee)
                manager.SwitchState(NPCState.Flee);

            if (pathAgent.IsStuck)
            {
                pathAgent.Stop();
                TryFlee();
            }
            else
            {
                TryFlee();
            }

            UpdateFacing(pathAgent.currentDirection);
            UpdateAnimation();
        }
        else if (manager.currentState == NPCState.Flee)
        {
            manager.SwitchState(manager.defaultState);
            wasMoving = false;
            if (anim != null)
                anim.Play("Idle");
        }
    }
    private Transform FindNearestEnemy()
    {
        Enemy_Move[] enemies =
            FindObjectsOfType<Enemy_Move>(true);
        Transform nearest = null;
        float best = float.MaxValue;
        foreach (Enemy_Move enemy in enemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                enemy.transform.position);

            if (distance < best)
            {
                best = distance;
                nearest = enemy.transform;
            }
        }
        return nearest;
    }
    private void TryFlee()
    {
        if (currentThreat == null ||
            safePoints == null ||
            safePoints.Length == 0)
            return;
        if (pathAgent.pathfinding == null)
            return;
        GridPathfinder2D finder =
            pathAgent.pathfinding.GetPathfinder(
                pathAgent.elevationLevel);
        if (finder == null)
            return;
        Vector2 bestPoint = Vector2.zero;
        float bestDistance = 0f;
        bool found = false;
        List<Vector2> testPath = new();
        foreach (Transform point in safePoints)
        {
            if (point == null)
                continue;
            float threatDistance = Vector2.Distance(
                point.position,
                currentThreat.position);
            if (threatDistance < safeDistance)
                continue;
            if (!finder.TryFindPath(
                    transform.position,
                    point.position,
                    testPath))
                continue;
            if (threatDistance > bestDistance)
            {
                bestDistance = threatDistance;
                bestPoint = point.position;
                found = true;
            }
        }
        if (found)
            pathAgent.SetDestination(bestPoint);
    }
    private void UpdateFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) < 0.01f)
            return;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (direction.x < 0f ? -1f : 1f);
        transform.localScale = scale;
    }
    private void UpdateAnimation()
    {
        if (pathAgent == null)
            return;
        bool moving = pathAgent.HasPath;
        if (moving == wasMoving)
            return;
        wasMoving = moving;
        if (anim != null)
            anim.Play(moving ? "Move" : "Idle");
    }
}
