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
        public int dryDaysAtSowing; // Bản lưu cũ không có trường này: tính khô từ đầu đợt như trước.
        public string seed;
    }

    [Serializable]
    private struct Bridge
    {
        public Vector3Int cell;
        public bool vertical;
    }

    [Serializable]
    private struct Chest
    {
        public Vector3Int cell;
        public PlayerSnapshot.Slot[] slots;
    }

    [Serializable]
    private struct Damage
    {
        public string key;
        public int health;
        public int initialHealth;

        // Save v1 cũ chỉ ghi máu còn lại; khi đó mọi cây trong bản đồ đều bắt đầu với 5 HP.
        private const int LegacyTreeHealth = 5;

        public bool TryResolve(ISavedResource node, out int remaining)
        {
            int previousMax = initialHealth;
            if (previousMax == 0)
                previousMax = node is TreeInteraction ? LegacyTreeHealth : node.InitialHealth;

            remaining = 0;
            if (previousMax <= 0 || health < 0 || health > previousMax) return false;
            // Giữ lượng sát thương đã nhận khi cân bằng lại, không tự hạ hay hồi sinh cây.
            if (health > 0) remaining = Mathf.Max(1, node.InitialHealth - (previousMax - health));
            return true;
        }
    }

    [Serializable]
    private struct Drop
    {
        public string item;
        public int count;
        public Vector3 position;
        public float delay;
    }

    [Serializable]
    private struct Resident
    {
        public string id;
        public int lastCollectedDay;
    }

    [Serializable]
    private struct SavedSprinkler
    {
        public Vector3Int cell;
        public int days;
    }

    [SerializeField] private List<SavedSprinkler> sprinklers;
    [SerializeField] private List<Plot> plots;
    [SerializeField] private List<Bridge> bridges;
    [SerializeField] private List<Chest> chests;
    [SerializeField] private List<Vector3Int> lanterns;
    [SerializeField] private List<Damage> damage;
    [SerializeField] private List<Drop> drops;
    [SerializeField] private bool penRepaired;
    [SerializeField] private List<Resident> residents;

    public static FarmSnapshot Capture(Scene scene)
    {
        var world = new World(scene);
        var save = new FarmSnapshot { plots = new(), damage = new(), drops = new() };
        if (world.Pen != null && world.Pen.IsRepaired)
        {
            save.penRepaired = true;
            save.residents = new List<Resident>();
            foreach (var animal in world.Pen.Animals)
                if (animal.InPen)
                    save.residents.Add(new Resident { id = animal.SaveId, lastCollectedDay = animal.LastCollectedDay });
        }
        if (world.Grid != null)
        {
            save.chests = new List<Chest>();
            save.lanterns = new List<Vector3Int>();
            foreach (var lantern in world.Grid.GetComponentsInChildren<PlacedLantern>())
                save.lanterns.Add(lantern.Cell);
            foreach (var chest in world.Grid.GetComponentsInChildren<StorageChest>())
                save.chests.Add(new Chest
                {
                    cell = chest.Cell,
                    slots = PlayerSnapshot.Slot.Capture(chest.Contents, StorageChest.Capacity)
                });
            save.sprinklers = new List<SavedSprinkler>();
            foreach (var machine in world.Grid.Sprinklers)
                save.sprinklers.Add(new SavedSprinkler { cell = machine.Cell, days = machine.DaysLeft });
            save.bridges = new List<Bridge>(world.Grid.Bridges.Count);
            foreach (var bridge in world.Grid.Bridges)
                save.bridges.Add(new Bridge { cell = bridge.Key, vertical = bridge.Value });
            foreach (var pair in world.Grid.Cultivated)
            {
                var tile = pair.Value;
                save.plots.Add(new Plot
                {
                    cell = pair.Key, wet = tile.IsWet, fertilized = tile.HasFertilizer,
                    dryDays = tile.DryDays, dryDaysAtSowing = tile.DryDaysAtSowing, age = tile.DaysGrown,
                    seed = tile.HasCrop ? tile.Crop.seedItem.id : string.Empty
                });
            }
        }

        // Hàng nghìn cây/đá trên bản đồ, chỉ ghi những đối tượng đã bị tác động.
        foreach (var pair in world.Nodes)
            if (pair.Value.Health != pair.Value.InitialHealth)
                save.damage.Add(new Damage
                {
                    key = pair.Key, health = pair.Value.Health, initialHealth = pair.Value.InitialHealth
                });
        foreach (var drop in world.Drops)
            save.drops.Add(new Drop
            {
                item = drop.Item.id, count = drop.Count, position = drop.transform.position,
                delay = drop.PickupDelayRemaining
            });
        return save;
    }

    public bool IsValid(Scene scene, InventoryCatalog catalog) =>
        IsValid(scene, catalog, int.MaxValue);

    internal bool IsValid(Scene scene, InventoryCatalog catalog, int day) =>
        scene.IsValid() && scene.isLoaded && Validate(new World(scene), catalog, day);

    private bool Validate(World world, InventoryCatalog catalog, int day = int.MaxValue)
    {
        if (catalog == null || catalog.items == null || catalog.crops == null ||
            plots == null || damage == null || drops == null) return false;
        // Save trước khi có chuồng: chưa tân trang và không có danh sách vật nuôi.
        if (penRepaired && (world.Pen == null || residents == null)) return false;
        if (residents != null)
        {
            foreach (var saved in residents)
            {
                if (!penRepaired || string.IsNullOrEmpty(saved.id) || saved.lastCollectedDay < 0 ||
                    saved.lastCollectedDay > day || !world.Animals.TryGetValue(saved.id, out var animal) ||
                    !world.CollectionDays.TryAdd(animal, saved.lastCollectedDay)) return false;
            }
        }
        var cells = new HashSet<Vector3Int>();
        if (lanterns != null)
            foreach (var cell in lanterns)
                if (world.Grid == null || !world.Grid.CanRestoreGroundObject(cell) || !cells.Add(cell) ||
                    catalog.LanternPrefab == null || catalog.GetItem(PlacedLantern.ItemId) == null) return false;
        if (chests != null)
            foreach (var chest in chests)
            {
                if (world.Grid == null || !world.Grid.CanRestoreGroundObject(chest.cell) || !cells.Add(chest.cell) ||
                    catalog.GetItem(StorageChest.ItemId)?.icon == null || catalog.OpenChest == null ||
                    !PlayerSnapshot.Slot.TryResolve(chest.slots, StorageChest.Capacity, catalog, out var stacks))
                    return false;
                world.SavedChests.Add(chest.cell, stacks);
            }
        if (sprinklers != null)
            foreach (var machine in sprinklers)
                if (world.Grid == null || machine.days < 0 || machine.days > Sprinkler.Capacity ||
                    machine.cell.z != 0 || !world.Grid.IsTillableGround(machine.cell) ||
                    (world.Grid.Water != null && world.Grid.Water.HasTile(machine.cell)) ||
                    !cells.Add(machine.cell)) return false;
        // Bản lưu cũ chưa có danh sách cầu.
        if (bridges != null)
            foreach (var bridge in bridges)
                if (world.Grid == null || !world.Grid.CanRestoreBridge(bridge.cell) || !cells.Add(bridge.cell))
                    return false;
        foreach (var plot in plots)
        {
            if (world.Grid == null || !world.Grid.CanRestorePlot(plot.cell, plot.dryDays) ||
                !cells.Add(plot.cell) || (plot.wet && plot.dryDays != 0) || plot.age < 0 ||
                plot.dryDaysAtSowing < 0 || plot.dryDaysAtSowing > plot.dryDays) return false;
            if (string.IsNullOrEmpty(plot.seed))
            {
                if (plot.age != 0 || plot.dryDaysAtSowing != 0) return false;
                continue;
            }
            var crop = catalog.GetCrop(catalog.GetItem(plot.seed));
            if (crop == null || crop.harvestItem == null || crop.TotalDaysToReady <= 0) return false;
        }
        foreach (var hit in damage)
        {
            if (string.IsNullOrEmpty(hit.key) || !world.Nodes.TryGetValue(hit.key, out var node) ||
                !hit.TryResolve(node, out int remaining) ||
                !world.SavedHealth.TryAdd(node, remaining)) return false;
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

        if (world.Pen != null)
        {
            world.Pen.SetRepaired(penRepaired);
            foreach (var animal in world.Pen.Animals)
            {
                bool captured = world.CollectionDays.TryGetValue(animal, out int lastDay);
                animal.SetResidence(captured ? world.Pen : null, lastDay);
            }
        }

        world.Grid?.ClearSprinklers();
        if (sprinklers != null)
            foreach (var machine in sprinklers)
                world.Grid.CreateSprinkler(machine.cell, machine.days);
        world.Grid?.ClearPlots();
        world.Grid?.ClearBridges();
        if (bridges != null)
            foreach (var bridge in bridges)
                world.Grid.RestoreBridge(bridge.cell, bridge.vertical);
        world.Grid?.SyncBridgeColliders();
        foreach (var plot in plots)
            world.Grid.RestorePlot(plot.cell, new TileState
            {
                IsTilled = true, IsWet = plot.wet, HasFertilizer = plot.fertilized,
                DryDays = plot.dryDays, DryDaysAtSowing = plot.dryDaysAtSowing, DaysGrown = plot.age,
                Crop = string.IsNullOrEmpty(plot.seed) ? null : catalog.GetCrop(catalog.GetItem(plot.seed))
            });

        foreach (var node in world.Nodes.Values)
        {
            if (world.SavedHealth.TryGetValue(node, out var health)) node.RestoreHealth(health);
            else if (node.Health != node.InitialHealth) node.RestoreHealth(node.InitialHealth);
        }

        if (world.Grid != null)
        {
            foreach (var old in world.Grid.GetComponentsInChildren<PlacedLantern>()) Remove(old.gameObject);
            foreach (var old in world.Grid.GetComponentsInChildren<StorageChest>()) Remove(old.gameObject);
        }
        if (lanterns != null)
            foreach (var cell in lanterns) catalog.LanternPrefab.Spawn(world.Grid, cell);
        foreach (var pair in world.SavedChests)
            StorageChest.Spawn(world.Grid, pair.Key, catalog).Contents.RestoreSlots(pair.Value, 0);

        foreach (var old in world.Drops) Remove(old.gameObject);
        foreach (var drop in drops)
            WorldItem.Spawn(catalog.GetItem(drop.item), drop.count, drop.position, scene, drop.delay);
    }

    private static void Remove(GameObject obj)
    {
        obj.SetActive(false);
        if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
        else UnityEngine.Object.DestroyImmediate(obj);
    }

    // Các bản đồ chơi có một lưới. Chỉ quét scene đang lưu, kể cả tài nguyên đã bị tắt.
    private sealed class World
    {
        public readonly GridManager Grid;
        public readonly AnimalPen Pen;
        public readonly Dictionary<string, FarmAnimal> Animals = new();
        public readonly Dictionary<FarmAnimal, int> CollectionDays = new();
        public readonly List<WorldItem> Drops = new();
        public readonly Dictionary<string, ISavedResource> Nodes = new();
        public readonly Dictionary<ISavedResource, int> SavedHealth = new();
        public readonly Dictionary<Vector3Int, ItemStack[]> SavedChests = new();

        public World(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (Grid == null) Grid = root.GetComponentInChildren<GridManager>();
                if (root.TryGetComponent<AnimalPen>(out var pen))
                {
                    if (Pen != null) throw new InvalidOperationException("Bản đồ có nhiều chuồng của ông.");
                    Pen = pen;
                    foreach (var animal in pen.Animals)
                        if (animal == null || string.IsNullOrWhiteSpace(animal.SaveId) ||
                            !Animals.TryAdd(animal.SaveId, animal))
                            throw new InvalidOperationException("Chuồng có vật nuôi thiếu hoặc trùng mã lưu.");
                }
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
