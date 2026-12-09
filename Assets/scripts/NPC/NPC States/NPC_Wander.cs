using System.Collections;
using UnityEngine;

public class NPC_Wander : MonoBehaviour
{
    [Header("漫游区域")]
    public float wanderWidth = 5f;
    public float wanderHeight = 5f;
    public Vector2 startingPosition;
    public float pauseDuration = 1f;

    public float speed = 2f;
    public Vector2 target;
    public PathAgent pathAgent;

    private Animator anim;
    private bool isPaused;
    private bool initialized;

    private void Awake()
    {
        anim = GetComponentInChildren<Animator>();

        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();

        if (pathAgent != null)
            pathAgent.speed = speed;

        if (startingPosition == Vector2.zero)
            startingPosition = transform.position;
    }

    private void Start()
    {
        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();

        if (pathAgent != null)
            pathAgent.speed = speed;

        initialized = true;
        StartWander();
    }

    private void OnEnable()
    {
        if (initialized)
            StartWander();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isPaused = true;

        if (pathAgent != null)
            pathAgent.Stop();
    }

    private void StartWander()
    {
        isPaused = false;
        StopAllCoroutines();
        StartCoroutine(PauseAndPickNewDestination());
    }

    private void Update()
    {
        if (isPaused || pathAgent == null)
            return;

        if (pathAgent.IsStuck)
        {
            pathAgent.Stop();
            StartWander();
            return;
        }

        pathAgent.SetDestination(target);
        UpdateFacing(pathAgent.currentDirection);

        if (!pathAgent.HasPath)
        {
            StartWander();
            return;
        }

        if (Vector2.Distance(transform.position, target) < 0.2f)
        {
            pathAgent.Stop();
            StartCoroutine(PauseAndPickNewDestination());
        }
    }

    private IEnumerator PauseAndPickNewDestination()
    {
        if (isPaused)
            yield break;

        isPaused = true;

        if (pathAgent != null)
            pathAgent.Stop();

        if (anim != null)
            anim.Play("Idle");

        yield return new WaitForSeconds(pauseDuration);

        bool found = false;

        for (int i = 0; i < 10; i++)
        {
            Vector2 candidate = GetRandomTarget();

            if (pathAgent == null ||
                pathAgent.TrySetDestination(candidate))
            {
                target = candidate;
                found = true;
                break;
            }
        }

        if (!found)
        {
            target = transform.position;
        }

        isPaused = false;

        if (anim != null)
            anim.Play("Move");
    }

    public void OnCollisionEnter2D(Collision2D collision)
    {
        if (!enabled || isPaused)
            return;

        StartCoroutine(PauseAndPickNewDestination());
    }

    private Vector2 GetRandomTarget()
    {
        float halfWidth = wanderWidth / 2f;
        float halfHeight = wanderHeight / 2f;

        int edge = Random.Range(0, 4);

        return edge switch
        {
            0 => new Vector2(
                startingPosition.x - halfWidth,
                Random.Range(
                    startingPosition.y - halfHeight,
                    startingPosition.y + halfHeight)),

            1 => new Vector2(
                startingPosition.x + halfWidth,
                Random.Range(
                    startingPosition.y - halfHeight,
                    startingPosition.y + halfHeight)),

            2 => new Vector2(
                Random.Range(
                    startingPosition.x - halfWidth,
                    startingPosition.x + halfWidth),
                startingPosition.y - halfHeight),

            _ => new Vector2(
                Random.Range(
                    startingPosition.x - halfWidth,
                    startingPosition.x + halfWidth),
                startingPosition.y + halfHeight)
        };
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) < 0.01f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (direction.x < 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(
            startingPosition,
            new Vector3(wanderWidth, wanderHeight, 0f));
    }
}
