using UnityEngine;


public class Enemy_Move : MonoBehaviour
{
    [Header("移动")]
    public float speed;
    private float speedMultiplier = 1f;
    [Header("检测")]
    public float playerDetectRange = 5;
    public Transform detectionPoint;
    public LayerMask playerMark;
    [SerializeField] private LayerMask obstacleLayer;
    [Header("攻击")]
    public float attackRange = 2;
    public float attackCooldown = 2;
    private float attackCooldownTimer;
    private float attackStateEndTime;
    [Header("巡逻/脱战")]
    [SerializeField] private float patrolRadius = 3f;
    [SerializeField] private float patrolWaitTime = 1.5f;
    [SerializeField] private float leashRange = 8f;
    [SerializeField] private float loseTargetTime = 2f;
    [SerializeField] private float idleTime = 1.5f;
    [Header("层级")]
    [SerializeField] private int elevationLevel = 0;
    [Header("视觉")]
    [SerializeField] private SpriteRenderer[] visuals;
    private readonly Collider2D[] hits = new Collider2D[4];
    [SerializeField] private PathAgent pathAgent;
    [Header("追击到最后可见位置")]
    private Vector2 lastSeenPosition;
    private bool hasLastSeen;
    private float searchTimer;

    private EnemyState enemyState;
    private Rigidbody2D rb;
    private Transform player;
    private Animator anim;
   
    private Vector2 homePosition;
    private Vector2 patrolTarget;

    private float lostTimer;
    private float idleTimer;
    private float patrolWaitTimer;
    private bool patrolPathFailed;
    private float patrolRetryTimer;
    private bool returnPathFailed;
    private float returnRetryTimer;

    private Vector2 failedChaseTarget;
    private float failedChaseCooldown;
    private const float FailedChaseRetryTime = 0.8f;
    private const float FailedTargetTolerance = 0.75f;

    private int facingDirection = -1;
    private WorldSpriteSorting spriteSorting;
    public int FacingDirection => facingDirection;
    public int ElevationLevel => elevationLevel;
    private void Awake()
    {
        if (visuals == null || visuals.Length == 0)
            visuals = GetComponentsInChildren<SpriteRenderer>(true);

        // 统一根节点的缩放，避免负缩放和 flipX 叠加。
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x);
        transform.localScale = scale;

        // 保持原来的默认朝向：之前根节点是 -1 缩放，现在用 flipX 实现。
        facingDirection = -1;
        foreach (var sr in visuals)
        {
            if (sr != null)
                sr.flipX = true;
        }

        spriteSorting = new WorldSpriteSorting(transform, visuals);
        spriteSorting.Apply(elevationLevel);
    }

    private void LateUpdate()
    {
        spriteSorting.Apply(elevationLevel);
    }
    private void Start()
    {
        homePosition=transform.position;
        patrolTarget = homePosition;
        rb = GetComponent<Rigidbody2D>();
        anim= GetComponent<Animator>();
        ChangeState(EnemyState.Idle);
        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();
        if (pathAgent != null)
        {
            pathAgent.elevationLevel = elevationLevel;
            pathAgent.speed=speed;
        }
    }
    private void Update()
    {
        if (enemyState == EnemyState.Knockback)
            return;
        if(attackCooldown>0f)
            attackCooldownTimer-=Time.deltaTime;

        if (failedChaseCooldown > 0f)
            failedChaseCooldown -= Time.deltaTime;

        CheckForPlayer();
        switch (enemyState)
        {
            case EnemyState.Idle:
                Idle();
                break;

            case EnemyState.Patrolling:
                Patrol();
                break;

            case EnemyState.Chasing:
                Chase();
                break;

            case EnemyState.Searching:
                pathAgent.Stop();
                searchTimer += Time.deltaTime;

                if (searchTimer >= 1f)
                {
                    hasLastSeen = false;
                    ChangeState(EnemyState.Returning);
                }
                break;

            case EnemyState.Attacking:
                pathAgent.Stop();
                if (Time.unscaledTime >= attackStateEndTime)
                    ChangeState(EnemyState.Idle);
                break;

            case EnemyState.Returning:
                ReturnHome();
                break;
        }
        if (pathAgent != null &&
    pathAgent.currentDirection.sqrMagnitude > 0.0001f)
        {
            SetFacing(pathAgent.currentDirection.x);
        }
    }
    private void Idle()
    {
        pathAgent.Stop();
        idleTimer += Time.deltaTime;
        if (idleTimer >= idleTime)
        {
            PickPatrolTarget();
            ChangeState(EnemyState.Patrolling);
        }
    }
    private void Patrol()
    {
        if (patrolPathFailed)
        {
            patrolRetryTimer += Time.deltaTime;

            if (patrolRetryTimer < patrolWaitTime)
                return;

            patrolRetryTimer = 0f;
            PickPatrolTarget();
            return;
        }

        if (pathAgent.IsStuck)
        {
            pathAgent.Stop();
            patrolPathFailed = true;
            patrolRetryTimer = 0f;
            return;
        }

        if (Vector2.Distance(transform.position, patrolTarget) <= 0.2f)
        {
            pathAgent.Stop();
            patrolWaitTimer += Time.deltaTime;

            if (patrolWaitTimer >= patrolWaitTime)
            {
                patrolWaitTimer = 0f;
                PickPatrolTarget();
            }

            return;
        }

        if (!pathAgent.HasPath)
        {
            pathAgent.Stop();
            patrolPathFailed = true;
            patrolRetryTimer = 0f;
        }
    }
    private void Chase()
    {
        if (pathAgent == null)
        {
            ChangeState(EnemyState.Returning);
            return;
        }

        if (player != null)
        {
            float distance = Vector2.Distance(transform.position, player.position);
            if (distance <= attackRange)
            {
                pathAgent.Stop();
                if (attackCooldownTimer <= 0f)
                {
                    attackCooldownTimer = attackCooldown;
                    ChangeState(EnemyState.Attacking);
                }
                return;
            }

            if (!pathAgent.TrySetDestination(player.position))
            {
                failedChaseTarget = player.position;
                failedChaseCooldown = FailedChaseRetryTime;
                player = null;
                hasLastSeen = false;
                ChangeState(EnemyState.Returning);
                return;
            }

            searchTimer = 0f;
            return;
        }

        if (hasLastSeen)
        {
            if (!pathAgent.TrySetDestination(lastSeenPosition))
            {
                failedChaseTarget = lastSeenPosition;
                failedChaseCooldown = FailedChaseRetryTime;
                hasLastSeen = false;
                ChangeState(EnemyState.Returning);
                return;
            }

            if (Vector2.Distance(transform.position, lastSeenPosition) <= 0.3f)
            {
                pathAgent.Stop();
                ChangeState(EnemyState.Searching);
            }

            return;
        }

        ChangeState(EnemyState.Returning);
    }
    private void ReturnHome()
    {
        if (pathAgent == null)
        {
            ChangeState(EnemyState.Idle);
            return;
        }

        if (Vector2.Distance(transform.position, homePosition) <= 0.3f)
        {
            pathAgent.Stop();
            returnPathFailed = false;
            returnRetryTimer = 0f;
            ChangeState(EnemyState.Idle);
            return;
        }

        if (returnPathFailed)
        {
            returnRetryTimer += Time.deltaTime;

            if (returnRetryTimer < 1f)
                return;

            returnRetryTimer = 0f;
        }

        if (!pathAgent.TrySetDestination(homePosition))
        {
            returnPathFailed = true;
            returnRetryTimer = 0f;
            pathAgent.Stop();
        }
    }
    private void MoveTo(Vector2 target)
    {
        if(pathAgent!=null)
            pathAgent.SetDestination(target);
    }
    private void SetFacing(float x)
    {
        int direction = x > 0f ? 1 : -1;
        if (direction == facingDirection)
            return;

        facingDirection = direction;

        if (visuals == null) return;

        foreach (var sr in visuals)
        {
            if (sr != null)
                sr.flipX = direction < 0;
        }
    }
    private void PickPatrolTarget()
    {
        patrolPathFailed = false;
        patrolRetryTimer = 0f;

        if (pathAgent == null)
        {
            patrolTarget = homePosition;
            patrolPathFailed = true;
            return;
        }

        for (int i = 0; i < 10; i++)
        {
            Vector2 candidate =
                homePosition +
                Random.insideUnitCircle * patrolRadius;

            if (pathAgent.TrySetDestination(candidate))
            {
                patrolTarget = candidate;
                patrolWaitTimer = 0f;
                return;
            }
        }

        patrolTarget = homePosition;
        patrolWaitTimer = 0f;
        patrolPathFailed = true;
        pathAgent.Stop();
    }
    public void SetSpeedMultiplier(float value)
    {
        speedMultiplier = Mathf.Max(0.1f, value);
        if (pathAgent != null)
            pathAgent.SetSpeedMultiplier(speedMultiplier);
    }
    private void CheckForPlayer()
    {
        if (detectionPoint == null) return;
        if (StatsManager.Instance != null && StatsManager.Instance.isDead)
        {
            ClearTargetAndReturn();
            return;
        }
        int count = Physics2D.OverlapCircleNonAlloc(detectionPoint.position,
            playerDetectRange, hits, playerMark);
        if (count == 0)
        {
            player = null;
            OnPlayerLost();
            return;
        }
        for(int i = 0; i < count; i++)
        {
            if (hits[i] == null) continue;
            Transform candidate=hits[i].transform;
            Player_Move playerMove = candidate.GetComponentInParent<Player_Move>();
            if (playerMove == null) continue;
            if (playerMove.CurrentElevation != elevationLevel) continue;
            if (!HasLineOfSight(candidate)) continue;

            Vector2 candidatePosition = candidate.position;

            if (failedChaseCooldown > 0f &&
                (candidatePosition - failedChaseTarget).sqrMagnitude <
                FailedTargetTolerance * FailedTargetTolerance)
                continue;

            failedChaseCooldown = 0f;
            player=candidate;
            lastSeenPosition=candidate.position;
            hasLastSeen=true;
            lostTimer = 0;
            searchTimer = 0;
            if (enemyState == EnemyState.Attacking)
                return;
            float distance = Vector2.Distance(transform.position,player.position);
            if (distance <= attackRange)
            {
               if(pathAgent!=null)pathAgent.Stop();
                if (attackCooldownTimer <= 0f)
                {
                    attackCooldownTimer = attackCooldown;
                    ChangeState(EnemyState.Attacking);
                }
                else
                    ChangeState(EnemyState.Idle);
                return;
            }
            ChangeState(EnemyState.Chasing);
            return;
        }
        player = null;
        OnPlayerLost();
    }
    private void OnPlayerLost()
    {
        if (enemyState == EnemyState.Attacking)
            return;

        if (enemyState == EnemyState.Searching)
            return;

        lostTimer += Time.deltaTime;
        if (lostTimer < loseTargetTime)
            return;
        player = null;
        if (!hasLastSeen)
        {
            ChangeState(EnemyState.Returning);
            return;
        }
        if(enemyState!=EnemyState.Chasing)
            ChangeState(EnemyState.Chasing);
    }

    private bool HasLineOfSight(Transform target)
    {
        if (target == null || detectionPoint == null)
            return false;
        if(obstacleLayer.value==0)
            return true;
        Vector2 origin = detectionPoint.position;
        Vector2 targetPos=target.position;
        RaycastHit2D hit = Physics2D.Linecast(origin, targetPos, obstacleLayer);
            return hit.collider == null;
    }
    public void ResetStare()
    {
       StopAllCoroutines();
        if(rb!=null)
            rb.velocity=Vector2.zero;
        ChangeState(EnemyState.Idle);
    }
    public void ChangeState(EnemyState newstate)
    {
        if (enemyState == newstate)
            return;
        if (anim != null)
        {
            anim.SetBool("isIdle", false);
            anim.SetBool("isChasing", false);
            anim.SetBool("isAttacking", false);
        }
        enemyState= newstate;
        if (newstate == EnemyState.Knockback && pathAgent != null)
            pathAgent.Stop();
        if (newstate == EnemyState.Returning)
        {
            returnPathFailed = false;
            returnRetryTimer = 0f;
        }
        if (newstate == EnemyState.Searching)
        {
            searchTimer = 0f;
        }
        if (newstate == EnemyState.Idle)
        {
            idleTimer = 0;
            lostTimer = 0;
            patrolWaitTimer = 0;
        }
        if (anim != null)
        {
            if (newstate == EnemyState.Idle ||
                newstate == EnemyState.Searching)
                anim.SetBool("isIdle", true);
            else if (newstate == EnemyState.Chasing || newstate == EnemyState.Patrolling
                || newstate == EnemyState.Returning)
                anim.SetBool("isChasing", true);
            else if (newstate == EnemyState.Attacking)
            {
                anim.SetBool("isAttacking", true);
                attackStateEndTime = Time.unscaledTime + 0.8f;
            }
        }
    }
    private void ClearTargetAndReturn()
    {
        player = null;
        hasLastSeen = false;
        lostTimer = 0f;
        searchTimer = 0f;
        failedChaseCooldown = 0f;
        if (pathAgent != null)
            pathAgent.Stop();
        ChangeState(EnemyState.Returning);
    }
    private void OnDrawGizmosSelected()
    {
        if (detectionPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(detectionPoint.position, playerDetectRange);
            Gizmos.color= Color.yellow;
            Gizmos.DrawWireSphere(detectionPoint.position, attackRange);
        }
        Gizmos.color = Color.green;
        Vector2 center = Application.isPlaying ? homePosition : transform.position;
        Gizmos.DrawWireSphere(center, patrolRadius);
       
    }
}
public enum EnemyState{
    Idle,
    Chasing,
    Attacking,
    Knockback,
    Returning,
    Patrolling,
    Searching,
}
