using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Place on an empty GameObject with an ItemData, or call Spawn for runtime loot.
[DisallowMultipleComponent]
public sealed class WorldItem : MonoBehaviour
{
    [SerializeField] private ItemData item;
    [SerializeField, Min(1)] private int count = 1;
    [SerializeField, Min(0.1f)] private float pickupRadius = 1.2f;

    private readonly List<Collider2D> nearby = new(4);
    private Transform icon;
    private float availableAt;
    private float nextCheck;
    private float spawnTime;

    public ItemData Item => item;
    public int Count => count;
    internal float PickupDelayRemaining => Mathf.Max(0f, availableAt - Time.time);

    public static WorldItem Spawn(ItemData item, int count, Vector3 position, Scene scene,
        float pickupDelay = 0f)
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
        if (catalog != null && catalog.dropShadow != null)
            CreateSprite("Shadow", catalog.dropShadow, 2);
        icon = CreateSprite("Icon", item.icon, 3);
    }

    private Transform CreateSprite(string label, Sprite sprite, int order)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Entities";
        renderer.sortingOrder = order;
        return child.transform;
    }

    private void Update()
    {
        float age = Time.time - spawnTime;
        float bounce = Mathf.Max(0f, 1f - age / 0.35f);
        float height = 0.48f + 0.07f * Mathf.Sin(age * 3.5f) + bounce * (1f - bounce) * 1.6f;
        icon.localPosition = Vector3.up * height;

        if (Time.timeScale == 0f || Time.time < availableAt || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.12f;

        // Retry even when a stationary player frees space or the drop delay expires.
        // No solid collider or extra trigger competes with world interactions.
        var scene = gameObject.scene;
        scene.GetPhysicsScene2D().OverlapCircle(transform.position, pickupRadius,
            ContactFilter2D.noFilter, nearby);
        foreach (var hit in nearby)
        {
            if (!hit.TryGetComponent<PlayerInventory>(out var player)) continue;
            // The player collider extends upwards; measure from the feet, not the head.
            Vector2 offset = player.transform.position - transform.position;
            if (offset.sqrMagnitude > pickupRadius * pickupRadius) continue;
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
        count = player.Add(item, count);
        if (count == 0)
        {
            gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(gameObject);
        }
        return before - count;
    }
}
