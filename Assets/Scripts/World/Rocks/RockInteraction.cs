using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RockInteraction : MonoBehaviour, IDestroyable, ISavedResource
{
    [SerializeField, Min(1)] private int health = 3;
    [SerializeField] private bool isSmall;
    [SerializeField, Min(1)] private int dropCount = 2;
    [SerializeField, Tooltip("Để trống để dùng đá (stone).")] private ItemData dropItem;
    [SerializeField, Min(0f), Tooltip("Thời gian chờ trước khi nhặt được đá (giây).")]
    private float pickupDelay = 0.2f;

    [Header("Hiệu ứng khi bị đập")]
    [SerializeField] private Color flashColor = Color.black;
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.4f;
    [SerializeField, Min(0f)] private float flashDuration = 0.1f;

    private SpriteRenderer sprite;
    private Color original;

    public int InitialHealth { get; private set; }
    public int Health => health;
    public bool IsSmall => isSmall;
    public bool CanTakeHit => this != null && isActiveAndEnabled && health > 0;

    private void Awake()
    {
        InitialHealth = health;
        if (!TryGetComponent(out sprite)) return;
        original = sprite.color;
        // Pebbles need a click target but must stay walkable.
        if (TryGetComponent<Collider2D>(out _)) return;
        var area = gameObject.AddComponent<BoxCollider2D>();
        area.isTrigger = true;
        area.offset = sprite.localBounds.center;
        area.size = sprite.localBounds.size;
    }

    void ISavedResource.RestoreHealth(int value)
    {
        StopAllCoroutines();
        if (sprite != null) sprite.color = original;
        health = value;
        gameObject.SetActive(value > 0);
    }

    public void ApplyHit(int damage)
    {
        if (damage <= 0 || !CanTakeHit) return;
        health = Mathf.Max(0, health - damage);
        if (health > 0)
        {
            if (Application.isPlaying && sprite != null && flashDuration > 0f && flashStrength > 0f)
            {
                StopAllCoroutines();
                StartCoroutine(Flash());
            }
            return;
        }

        if (Application.isPlaying)
        {
            var item = dropItem != null ? dropItem : InventoryCatalog.Instance?.rockDrop;
            if (item != null) WorldItem.Spawn(item, dropCount, transform.position, gameObject.scene, pickupDelay);
        }
        gameObject.SetActive(false);
    }

    private IEnumerator Flash()
    {
        sprite.color = Color.Lerp(original, flashColor, flashStrength);
        yield return new WaitForSeconds(flashDuration);
        if (sprite != null) sprite.color = original;
    }
}
