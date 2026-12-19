using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Place on an empty GameObject with an ItemData, or call Spawn for runtime loot.
[DisallowMultipleComponent]
public sealed class WorldItem : MonoBehaviour
{
    [SerializeField] private ItemData item;
    [SerializeField, Min(1)] private int count = 1;
    [SerializeField, Min(0f), Tooltip("0: dùng bán kính trong InventoryCatalog.")]
    private float pickupRadius;

    private readonly List<Collider2D> nearby = new(4);
    private InventoryCatalog.WorldItemSettings settings;
    private Transform icon;
    private float availableAt;
    private float nextCheck;
    private float spawnTime;

    public ItemData Item => item;
    public int Count => count;
    internal float PickupDelayRemaining => Mathf.Max(0f, availableAt - Time.time);

    public static WorldItem Spawn(ItemData item, int count, Vector3 position, Scene scene) =>
        Spawn(item, count, position, scene, InventoryCatalog.Instance?.WorldItems.pickupDelay ?? 0f);

    public static WorldItem Spawn(ItemData item, int count, Vector3 position, Scene scene, float pickupDelay)
    {
        if (item == null || count <= 0 || !scene.IsValid() || !scene.isLoaded) return null;

        var obj = new GameObject($"Drop: {item.id}");
        SceneManager.MoveGameObjectToScene(obj, scene);
        obj.transform.position = position;
        var drop = obj.AddComponent<WorldItem>();
        drop.item = item;
        drop.count = count;
        drop.availableAt = Time.time + Mathf.Max(0f, pickupDelay);
        return drop;
    }

    private void Start()
    {
        if (item == null || count <= 0)
        {
            Debug.LogWarning("WorldItem requires an item and a positive count.", this);
            enabled = false;
            return;
        }

        spawnTime = Time.time;
        var catalog = InventoryCatalog.Instance;
        if (catalog == null)
            Debug.LogError("WorldItem: thiếu InventoryCatalog trong Resources. Dùng cấu hình mặc định.", this);
        settings = catalog != null ? catalog.WorldItems : new InventoryCatalog.WorldItemSettings();
        if (catalog != null && catalog.dropShadow != null)
            CreateSprite("Shadow", catalog.dropShadow, settings.shadowOrder, settings.shadowScale);
        icon = CreateSprite("Icon", item.icon, settings.iconOrder, settings.iconScale);
    }

    private Transform CreateSprite(string label, Sprite sprite, int order, float scale)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        child.transform.localScale = Vector3.one * scale;
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = settings.sortingLayer;
        renderer.sortingOrder = order;
        return child.transform;
    }

    private void Update()
    {
        float age = Time.time - spawnTime;
        float bounce = settings.bounceDuration > 0f ? Mathf.Clamp01(age / settings.bounceDuration) : 1f;
        float height = settings.hoverHeight + settings.hoverAmplitude * Mathf.Sin(age * settings.hoverSpeed)
            + 4f * bounce * (1f - bounce) * settings.bounceHeight;
        icon.localPosition = Vector3.up * height;

        if (Time.timeScale == 0f || Time.time < availableAt || Time.time < nextCheck) return;
        nextCheck = Time.time + settings.checkInterval;

        // Retry even when a stationary player frees space or the drop delay expires.
        // No solid collider or extra trigger competes with world interactions.
        var scene = gameObject.scene;
        float radius = pickupRadius > 0f ? pickupRadius : settings.pickupRadius;
        scene.GetPhysicsScene2D().OverlapCircle(transform.position, radius,
            ContactFilter2D.noFilter, nearby);
        foreach (var hit in nearby)
        {
            if (!hit.TryGetComponent<PlayerInventory>(out var player)) continue;
            // The player collider extends upwards; measure from the feet, not the head.
            Vector2 offset = player.transform.position - transform.position;
            if (offset.sqrMagnitude > radius * radius) continue;
            TryCollect(player);
            if (count == 0) break;
        }
        nearby.Clear();
    }

    public int TryCollect(PlayerInventory player)
    {
        if (!isActiveAndEnabled || item == null || count <= 0 || Time.time < availableAt ||
            player == null || !player.isActiveAndEnabled || player.gameObject.scene != gameObject.scene)
            return 0;

        int before = count;
        count = player.CollectFrom(item, count, transform.position);
        if (count == 0)
        {
            gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(gameObject);
        }
        return before - count;
    }
}
