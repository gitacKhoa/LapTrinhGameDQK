using UnityEngine;

// Kết quả của play cho biết đã bắt đầu động tác; chỉ impact trả về true mới tính công.
public delegate bool PlayToolAction(PlayerAnimationController.Anim motion, System.Func<bool> impact);

public class CellInteraction
{
    private readonly JournalEvents journal;
    private readonly PlayerToolController tools;
    private readonly HoeHandler hoeHandler;
    private readonly WateringHandler wateringHandler;
    private readonly CropHandler cropHandler;
    private readonly GridManager grid;
    private readonly PlayerInventory inventory;

    private string SelectedItem => inventory != null ? inventory.SelectedStack.Item?.id : null;

    internal bool CanTarget(Vector3Int cell) => SelectedItem switch
    {
        Sprinkler.ItemId => grid.CanPlaceSprinkler(cell),
        "plank" => grid.CanPlaceBridge(cell),
        StorageChest.ItemId => grid.CanPlaceGroundObject(cell, inventory.transform.position),
        PlacedLantern.ItemId => inventory.SelectedStack.Item.IsPlaceable &&
            grid.CanPlaceGroundObject(cell, inventory.transform.position),
        _ => true
    };

    public CellInteraction(GridManager gridManager, PlayerInventory inventory, JournalEvents events = null,
        PlayerAudio audio = null)
    {
        journal = events;
        tools = inventory != null ? inventory.GetComponent<PlayerToolController>() : null;
        grid = gridManager;
        this.inventory = inventory;
        hoeHandler = new HoeHandler(gridManager, events, audio);
        wateringHandler = new WateringHandler(gridManager, events, audio);
        cropHandler = new CropHandler(gridManager, inventory, events, audio);
    }

    public bool Interact(
        Vector3Int cell,
        PlayerToolController.ToolType tool, PlayToolAction play)
    {
        if (grid.TryGetSprinkler(cell, out var machine))
            return UseSprinkler(machine, tool, play);
        if (SelectedItem is "plank" or Sprinkler.ItemId or StorageChest.ItemId or PlacedLantern.ItemId) return PlaceItem(cell, play);
        // A watering can can maintain a ripe plant without picking it.
        if (tool == PlayerToolController.ToolType.WateringCan) return wateringHandler.Execute(cell, play, tools != null && tools.IsUpgraded(tool));
        if (cropHandler.Execute(cell, play)) return true;
        switch (tool)
        {
            case PlayerToolController.ToolType.Hoe:
                return hoeHandler.Execute(cell, play);

            case PlayerToolController.ToolType.Hammer:
                HammerHandler.Build(cell);
                break;
        }

        return false;
    }

    private bool UseSprinkler(Sprinkler machine, PlayerToolController.ToolType tool, PlayToolAction play)
    {
        bool remove = tool == PlayerToolController.ToolType.Pickaxe;
        if (!remove && tool != PlayerToolController.ToolType.WateringCan)
        {
            inventory.Notify($"Máy tưới: còn {machine.DaysLeft}/2 ngày nước. Dùng bình để nạp, cúp để tháo.");
            return false;
        }
        if (!remove && machine.DaysLeft == Sprinkler.Capacity)
        {
            inventory.Notify("Bình chứa đã đầy.");
            return false;
        }
        return play(remove ? PlayerAnimationController.Anim.Mine : PlayerAnimationController.Anim.Water, () =>
        {
            if (machine == null || !machine.gameObject.activeSelf || tools.CurrentTool != tool ||
                inventory.BlocksGameplay) return false;
            if (!remove)
            {
                if (!machine.Refill()) return false;
                inventory.Notify("Đã nạp nước cho hôm nay và ngày mai.");
                return true;
            }
            var item = InventoryCatalog.Instance.GetItem(Sprinkler.ItemId);
            if (!inventory.Model.TryAddExact(item, 1))
            {
                inventory.Notify("Túi đầy. Hãy để trống chỗ trước khi tháo máy.");
                return false;
            }
            grid.RemoveSprinkler(machine);
            return true;
        });
    }

    private bool PlaceItem(Vector3Int cell, PlayToolAction play)
    {
        if (inventory.BlocksGameplay || !CanTarget(cell)) return false;
        int slot = inventory.SelectedSlot;
        var item = inventory.SelectedStack.Item;
        return play(PlayerAnimationController.Anim.Harvest, () =>
        {
            if (inventory == null || grid == null || inventory.BlocksGameplay ||
                inventory.SelectedSlot != slot || inventory.SelectedStack.Item != item) return false;
            if (item.id == "plank")
            {
                if (!grid.TryPlaceBridge(cell, inventory.transform.position)) return false;
            }
            else
            {
                if (!CanTarget(cell)) return false;
                var catalog = InventoryCatalog.Instance;
                if (item.id == Sprinkler.ItemId) grid.CreateSprinkler(cell, 0);
                else if (item.id == PlacedLantern.ItemId) catalog.LanternPrefab.Spawn(grid, cell);
                else StorageChest.Spawn(grid, cell, catalog);
            }
            inventory.Model.Take(slot, 1);
            if (item.id == Sprinkler.ItemId) inventory.Notify("Máy đã đặt. Dùng bình tưới để nạp nước.");
            if (item.id == "plank") journal?.Farm(FarmAction.BuildBridge);
            return true;
        });
    }
}
