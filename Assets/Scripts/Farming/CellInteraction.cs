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
        if (SelectedItem is "plank" or StorageChest.ItemId or PlacedLantern.ItemId) return PlaceItem(cell, play);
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
                if (item.id == PlacedLantern.ItemId) catalog.LanternPrefab.Spawn(grid, cell);
                else StorageChest.Spawn(grid, cell, catalog);
            }
            inventory.Model.Take(slot, 1);
            if (item.id == "plank") journal?.Farm(FarmAction.BuildBridge);
            return true;
        });
    }
}
