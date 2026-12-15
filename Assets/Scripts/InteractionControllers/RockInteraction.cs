using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RockInteraction : MonoBehaviour, IDestroyable
{
    [SerializeField, Min(1)] private int health = 3;
    [SerializeField] private bool isSmall;
    [SerializeField, Min(1)] private int dropCount = 2;
    [SerializeField, Tooltip("Để trống để dùng đá (stone).")] private ItemData dropItem;

    public int Health => health;
    public bool IsSmall => isSmall;
    public bool CanTakeHit => this != null && isActiveAndEnabled && health > 0;

    private void Awake()
    {
        // Pebbles need a click target but must stay walkable.
        if (TryGetComponent<Collider2D>(out _) || !TryGetComponent<SpriteRenderer>(out var sprite)) return;
        var area = gameObject.AddComponent<BoxCollider2D>();
        area.isTrigger = true;
        area.offset = sprite.localBounds.center;
        area.size = sprite.localBounds.size;
    }

    public void ApplyHit()
    {
        if (!CanTakeHit) return;
        health--;
        if (health > 0)
        {
            if (Application.isPlaying && TryGetComponent<SpriteRenderer>(out var sprite))
                StartCoroutine(Flash(sprite));
            return;
        }

        if (Application.isPlaying)
        {
            var item = dropItem != null ? dropItem : InventoryCatalog.Instance?.GetItem("stone");
            if (item != null) WorldItem.Spawn(item, dropCount, transform.position, gameObject.scene, 0.2f);
        }
        gameObject.SetActive(false);
    }

    private static IEnumerator Flash(SpriteRenderer sprite)
    {
        var original = sprite.color;
        sprite.color = Color.Lerp(original, Color.black, 0.4f);
        yield return new WaitForSeconds(0.1f);
        if (sprite != null) sprite.color = original;
    }
}
