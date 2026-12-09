using System.Collections;
using UnityEngine;

public class NPC_Patro : MonoBehaviour
{
    public float speed = 2f;
    public Vector2[] partorlPoints;
    public float pauseDuration = 1.5f;

    public PathAgent pathAgent;

    private bool isPaused;
    private bool initialized;
    private Vector2 target;
    private int currentPatrolIndex;
    private Animator anim;

    private void Awake()
    {
        anim = GetComponentInChildren<Animator>();

        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();

        if (pathAgent != null)
            pathAgent.speed = speed;
    }

    private void Start()
    {
        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();

        if (pathAgent != null)
            pathAgent.speed = speed;

        initialized = true;
        StartPatrol();
    }

    private void OnEnable()
    {
        if (initialized)
            StartPatrol();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isPaused = true;

        if (pathAgent != null)
            pathAgent.Stop();
    }

    private void StartPatrol()
    {
        isPaused = false;
        StopAllCoroutines();

        if (partorlPoints == null || partorlPoints.Length == 0)
            return;

        StartCoroutine(SetPatrolPoint());
    }

    private void Update()
    {
        if (isPaused || pathAgent == null)
            return;

        if (pathAgent.IsStuck)
        {
            pathAgent.Stop();
            StartPatrol();
            return;
        }

        pathAgent.SetDestination(target);
        UpdateFacing(pathAgent.currentDirection);

        if (!pathAgent.HasPath)
        {
            StartPatrol();
            return;
        }

        if (Vector2.Distance(transform.position, target) < 0.2f)
        {
            pathAgent.Stop();
            StartCoroutine(SetPatrolPoint());
        }
    }

    private IEnumerator SetPatrolPoint()
    {
        if (isPaused)
            yield break;

        isPaused = true;

        if (pathAgent != null)
            pathAgent.Stop();

        if (anim != null)
            anim.Play("Idle");

        yield return new WaitForSeconds(pauseDuration);

        if (partorlPoints == null || partorlPoints.Length == 0)
        {
            isPaused = false;
            yield break;
        }

        bool found = false;

        for (int i = 0; i < partorlPoints.Length; i++)
        {
            currentPatrolIndex =
                (currentPatrolIndex + 1) % partorlPoints.Length;

            target = partorlPoints[currentPatrolIndex];

            if (pathAgent == null ||
                pathAgent.TrySetDestination(target))
            {
                found = true;
                break;
            }
        }

        if (!found)
        {
            isPaused = false;
            yield break;
        }

        isPaused = false;

        if (anim != null)
            anim.Play("Move");
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) < 0.01f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (direction.x < 0f ? -1f : 1f);
        transform.localScale = scale;
    }
}
