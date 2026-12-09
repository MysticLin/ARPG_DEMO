using UnityEngine;

public class Loot : MonoBehaviour
{
    public ItemSO itemSO;
    public SpriteRenderer sr;
    public Animator anim;
    public bool canBePickedUp=true;
    public int quantity;
    public string lootId;
    public LootPool Pool { get;set; }
    [SerializeField]private float pickupDelay = 0.8f;
    [SerializeField] private int elevationLevel;
    private bool picked;
    private Sprite defaultSprite;
    private Color visibleColor;
    private Vector3 spriteLocalPosition;
    private Vector3 spriteLocalScale;

    private void Awake()
    {
        if (sr == null)
            sr = GetComponentInChildren<SpriteRenderer>(true);

        if (sr != null)
        {
            defaultSprite = sr.sprite;
            visibleColor = sr.color;
            spriteLocalPosition = sr.transform.localPosition;
            spriteLocalScale = sr.transform.localScale;
        }

        if (anim != null)
            anim.enabled = false;
    }

    private void Start()
    {
        if (Pool == null && string.IsNullOrEmpty(lootId))
        {
            lootId = $"{gameObject.scene.name}:{gameObject.name}:{transform.position.x:F2}:{transform.position.y:F2}";
        }

        ResetPresentation();
        ApplyWorldState(gameObject.scene.name);
    }
    private void OnValidate()
    {
        if (itemSO != null)
        UpdateAppearance();
    }
    public void Initialize(ItemSO itemSO, int quantity, int elevation = 0)
    {
        CancelInvoke();
        picked = false;
        this.itemSO = itemSO;
        this.quantity = quantity;
        elevationLevel = elevation;
        canBePickedUp = false;
        ResetPresentation();
        Invoke(nameof(EnablePickup), pickupDelay);
    }

    private void ResetPresentation()
    {
        // The pickup clip fades and stretches the sprite. Start each spawn from its authored pose.
        if (anim != null)
            anim.enabled = false;

        if (sr == null)
            return;

        sr.enabled = true;
        sr.color = visibleColor;
        sr.transform.localPosition = spriteLocalPosition;
        sr.transform.localScale = spriteLocalScale;
        UpdateAppearance();
        WorldSpriteSorting.ApplySprite(sr, elevationLevel, transform.position.y);
    }
    private void EnablePickup()
    {
        if (picked) return;
        canBePickedUp =true;
    }
    private void UpdateAppearance()
    {
        if (sr == null || itemSO == null) return;
        sr.sprite = itemSO.icon != null ? itemSO.icon : defaultSprite;
        this.name = itemSO.itemName;
    }
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (picked || !canBePickedUp) return;
        if (!collision.CompareTag("Player")) return;
        if (itemSO == null || quantity <= 0) return;
        if (InventoryManager.Instance == null) return;
        int left = InventoryManager.Instance.TryAddItem(itemSO, quantity);
        if (left > 0)
        {
            quantity = left;
            canBePickedUp = false;
            Invoke(nameof(EnablePickup), 1f);
            return;
        }
        picked = true;
        if (WorldStateManager.Instance != null &&
    !string.IsNullOrEmpty(lootId))
        {
            WorldStateManager.Instance.MarkLootRemoved(
                gameObject.scene.name,
                lootId);
        }
        if (anim != null)
        {
            anim.enabled = true;
            anim.Play("LootPickUp", 0, 0f);
        }
        Invoke(nameof(Despawn), 0.5f);
    }
    private void Despawn()
    {
        if (Pool != null)
            Pool.Release(this);
        else
            Destroy(gameObject);
    }
    public void ApplyWorldState(string sceneName)
    {
        if (WorldStateManager.Instance == null) return;
        if (string.IsNullOrEmpty(lootId)) return;

        if (WorldStateManager.Instance.IsLootRemoved(sceneName, lootId))
            gameObject.SetActive(false);
    }
}
