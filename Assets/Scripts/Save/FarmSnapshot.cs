using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Nút tài nguyên tự khôi phục cả va chạm và hình ảnh, không thực hiện lại cú đánh/rơi đồ.
internal interface ISavedResource
{
    Transform transform { get; }
    int InitialHealth { get; }
    int Health { get; }
    void RestoreHealth(int health);
}

[Serializable]
public sealed class FarmSnapshot
{
    [Serializable]
    private struct Plot
    {
        public Vector3Int cell;
        public bool wet, fertilized;
        public int dryDays, age;
        public string seed;
    }

    [Serializable]
    private struct Damage
    {
        public string key;
        public int health;
    }

    [Serializable]
    private struct Drop
    {
        public string item;
        public int count;
        public Vector3 position;
        public float delay;
    }

    [SerializeField] private List<Plot> plots;
    [SerializeField] private List<Damage> damage;
    [SerializeField] private List<Drop> drops;

    public static FarmSnapshot Capture(Scene scene)
    {
        var world = new World(scene);
        var save = new FarmSnapshot { plots = new(), damage = new(), drops = new() };
        if (world.Grid != null)
        {
            foreach (var pair in world.Grid.Cultivated)
            {
                var tile = pair.Value;
                save.plots.Add(new Plot
                {
                    cell = pair.Key, wet = tile.IsWet, fertilized = tile.HasFertilizer,
                    dryDays = tile.DryDays, age = tile.DaysGrown,
                    seed = tile.HasCrop ? tile.Crop.seedItem.id : string.Empty
                });
            }
        }

        // Hàng nghìn cây/đá trên bản đồ, chỉ ghi những đối tượng đã bị tác động.
        foreach (var pair in world.Nodes)
            if (pair.Value.Health != pair.Value.InitialHealth)
                save.damage.Add(new Damage { key = pair.Key, health = pair.Value.Health });
        foreach (var drop in world.Drops)
            save.drops.Add(new Drop
            {
                item = drop.Item.id, count = drop.Count, position = drop.transform.position,
                delay = drop.PickupDelayRemaining
            });
        return save;
    }

    public bool IsValid(Scene scene, InventoryCatalog catalog) =>
        scene.IsValid() && scene.isLoaded && Validate(new World(scene), catalog);

    private bool Validate(World world, InventoryCatalog catalog)
    {
        if (catalog == null || catalog.items == null || catalog.crops == null ||
            plots == null || damage == null || drops == null) return false;
        var cells = new HashSet<Vector3Int>();
        foreach (var plot in plots)
        {
            if (world.Grid == null || !world.Grid.CanRestorePlot(plot.cell, plot.dryDays) ||
                !cells.Add(plot.cell) || (plot.wet && plot.dryDays != 0) || plot.age < 0) return false;
            if (string.IsNullOrEmpty(plot.seed))
            {
                if (plot.age != 0) return false;
                continue;
            }
            var crop = catalog.GetCrop(catalog.GetItem(plot.seed));
            if (crop == null || crop.harvestItem == null || plot.age > crop.TotalDaysToReady) return false;
        }
        foreach (var hit in damage)
        {
            if (string.IsNullOrEmpty(hit.key) || !world.Nodes.TryGetValue(hit.key, out var node) ||
                hit.health < 0 || hit.health > node.InitialHealth ||
                !world.SavedHealth.TryAdd(node, hit.health)) return false;
        }
        foreach (var drop in drops)
            if (string.IsNullOrEmpty(drop.item) || catalog.GetItem(drop.item) == null || drop.count <= 0 ||
                !float.IsFinite(drop.position.sqrMagnitude) || !float.IsFinite(drop.delay) || drop.delay < 0f)
                return false;
        return true;
    }

    public void Restore(Scene scene, InventoryCatalog catalog)
    {
        var world = new World(scene);
        if (!Validate(world, catalog)) throw new InvalidOperationException("Dữ liệu nông trại không hợp lệ.");

        world.Grid?.ClearPlots();
        foreach (var plot in plots)
            world.Grid.SetTileState(plot.cell, new TileState
            {
                IsTilled = true, IsWet = plot.wet, HasFertilizer = plot.fertilized,
                DryDays = plot.dryDays, DaysGrown = plot.age,
                Crop = string.IsNullOrEmpty(plot.seed) ? null : catalog.GetCrop(catalog.GetItem(plot.seed))
            });

        foreach (var node in world.Nodes.Values)
        {
            if (world.SavedHealth.TryGetValue(node, out var health)) node.RestoreHealth(health);
            else if (node.Health != node.InitialHealth) node.RestoreHealth(node.InitialHealth);
        }

        foreach (var old in world.Drops)
        {
            old.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject);
            else UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        foreach (var drop in drops)
            WorldItem.Spawn(catalog.GetItem(drop.item), drop.count, drop.position, scene, drop.delay);
    }

    // Các bản đồ chơi có một lưới. Chỉ quét scene đang lưu, kể cả tài nguyên đã bị tắt.
    private sealed class World
    {
        public readonly GridManager Grid;
        public readonly List<WorldItem> Drops = new();
        public readonly Dictionary<string, ISavedResource> Nodes = new();
        public readonly Dictionary<ISavedResource, int> SavedHealth = new();

        public World(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (Grid == null) Grid = root.GetComponentInChildren<GridManager>();
                foreach (var drop in root.GetComponentsInChildren<WorldItem>())
                    if (drop.isActiveAndEnabled && drop.Item != null && drop.Count > 0) Drops.Add(drop);
                foreach (var node in root.GetComponentsInChildren<ISavedResource>(true))
                {
                    if (node.InitialHealth <= 0) continue; // Chưa chạy Awake, bị tắt từ đầu trong scene.
                    var t = node.transform;
                    // Tên + vị trí cố định của từng cây/viên đá, độc lập với InstanceID và các drop tạm.
                    var position = Vector3Int.RoundToInt(t.position * 1000f);
                    string key = FormattableString.Invariant($"{t.name}@{position.x},{position.y},{position.z}");
                    int duplicate = 0;
                    while (!Nodes.TryAdd(duplicate == 0 ? key : $"{key}#{duplicate}", node)) duplicate++;
                }
            }
        }
    }
}
