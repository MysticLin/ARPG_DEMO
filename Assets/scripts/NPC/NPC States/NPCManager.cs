using UnityEngine;

public class NPCManager : MonoBehaviour
{
    public NPCState currentState;
    public NPCState defaultState;

    public NPC_Patro patrol;
    public NPC_Wander wander;
    public NPC_Talk talk;
    public NPC_Flee flee;

    public PathAgent pathAgent;
    public Animator anim;

    private Rigidbody2D rb;
    private WorldSpriteSorting spriteSorting;
    private bool initialized;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (patrol == null)
            patrol = GetComponent<NPC_Patro>();

        if (wander == null)
            wander = GetComponent<NPC_Wander>();

        if (talk == null)
            talk = GetComponent<NPC_Talk>();

        if (flee == null)
            flee = GetComponent<NPC_Flee>();

        if (pathAgent == null)
            pathAgent = GetComponent<PathAgent>();

        if (pathAgent == null)
            pathAgent = gameObject.AddComponent<PathAgent>();

        spriteSorting = new WorldSpriteSorting(transform, GetComponentsInChildren<SpriteRenderer>(true));
        spriteSorting.Apply(pathAgent.elevationLevel);
    }

    private void LateUpdate()
    {
        spriteSorting.Apply(pathAgent != null ? pathAgent.elevationLevel : 0);
    }

    private void Start()
    {
        initialized = true;
        defaultState = currentState;

        if (defaultState == NPCState.Flee)
            defaultState = NPCState.Patrol;

        SwitchState(currentState);
    }

    public void SwitchState(NPCState newState)
    {
        currentState = newState;

        if (rb != null && newState == NPCState.Idle)
            rb.velocity = Vector2.zero;

        if (anim != null && newState == NPCState.Idle)
            anim.Play("Idle");

        if (patrol != null)
            patrol.enabled = newState == NPCState.Patrol;

        if (wander != null)
            wander.enabled = newState == NPCState.Wander;

        if (talk != null)
            talk.enabled = newState == NPCState.Talk;

        // Flee 组件保持启用，由它自己检测危险并切换状态。
        if (flee != null)
            flee.enabled = true;

        if (pathAgent != null && newState != NPCState.Flee)
        {
            if (newState == NPCState.Idle || newState == NPCState.Talk)
                pathAgent.Stop();
        }
    }

    public bool IsInitialized => initialized;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            SwitchState(NPCState.Talk);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            SwitchState(defaultState);
    }
}

public enum NPCState
{
    Default,
    Idle,
    Patrol,
    Wander,
    Talk,
    Flee,
}
