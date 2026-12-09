using System.Collections.Generic;
using UnityEngine;

public class LootPool : MonoBehaviour
{
    [SerializeField] private Loot LootPrefab;
    [SerializeField] private int initialSize = 5;
    private readonly Queue<Loot> pool = new();
    private void Awake()
    {
        for(int i = 0; i < initialSize; i++)
            pool.Enqueue(Create());
    }
    private Loot Create()
    {
        Loot loot = Instantiate(LootPrefab, transform);
        loot.gameObject.SetActive(false);
        loot.Pool = this;
        return loot;    
    }
    public Loot Get(ItemSO item, int quantity, Vector2 position, int elevation = 0)
    {
        Loot loot=pool.Count>0?pool.Dequeue():Create();
        // The pool can live under a screen-space canvas with a different world scale.
        Transform lootTransform = loot.transform;
        lootTransform.SetParent(null, false);
        lootTransform.SetPositionAndRotation(position, Quaternion.identity);
        lootTransform.localScale = LootPrefab.transform.localScale;
        loot.gameObject.SetActive(true);
        loot.Initialize(item, quantity, elevation);
        return loot;
    }
    public void Release(Loot loot)
    {
        loot.CancelInvoke();
        loot.gameObject.SetActive(false);
        loot.transform.SetParent(transform, false);
        pool.Enqueue(loot);
    }

}
