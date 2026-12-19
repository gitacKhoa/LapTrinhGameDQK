using UnityEngine;

// Người chơi gieo, bón và thu hoạch. GridManager quyết định thay đổi nào hợp lệ.
public sealed class CropHandler
{
    private readonly GridManager grid;
    private readonly PlayerInventory inventory;
    private readonly JournalEvents events;
    private readonly PlayerAudio audio;

    public CropHandler(GridManager grid, PlayerInventory inventory, JournalEvents events = null, PlayerAudio audio = null)
    {
        this.grid = grid;
        this.inventory = inventory;
        this.events = events;
        this.audio = audio;
    }

    public bool Execute(Vector3Int cell, PlayToolAction play)
    {
        if (inventory == null || inventory.IsOpen || grid == null) return false;
        var state = grid.GetTileState(cell);
        if (!state.IsTilled) return false;
        if (state.IsReady && !grid.IsBlocked(cell))
            return play(PlayerAnimationController.Anim.Harvest,
                () => Harvest(cell));

        int slot = inventory.SelectedSlot;
        var item = inventory.SelectedStack.Item;
        if (item != null && item.category == ItemCategory.Fertilizer && grid.CanFertilize(cell))
            return play(PlayerAnimationController.Anim.Harvest,
                () => UseItem(cell, slot, item, null));

        var crop = InventoryCatalog.Instance.GetCrop(item);
        if (crop != null && grid.CanPlant(cell, crop))
            return play(PlayerAnimationController.Anim.Harvest,
                () => UseItem(cell, slot, item, crop));

        if (!state.HasCrop) return false;
        string moisture = state.IsWilted ? "Đang héo, cần tưới" : state.IsWet ? "Đã tưới" : "Đất khô";
        string fertilizer = state.HasFertilizer ? " · Đã bón" : "";
        inventory.Notify($"{state.Crop.displayName}  {state.DaysGrown}/{state.Crop.TotalDaysToReady} ngày · {moisture}{fertilizer}");
        return true;
    }

    private bool UseItem(Vector3Int cell, int slot, ItemData item, CropData crop)
    {
        // The player may switch slots or drop the stack before the contact frame.
        if (grid == null || inventory == null || inventory.IsOpen || inventory.Model[slot].Item != item) return false;
        bool applied = crop != null ? grid.TryPlant(cell, crop) : grid.TryFertilize(cell);
        if (!applied) return false;
        inventory.Model.Take(slot, 1);
        events?.Farm(crop != null ? FarmAction.Sow : FarmAction.Fertilize, item);
        if (audio != null) audio.PlayAt(crop != null ? WorldSound.Sow : WorldSound.Fertilize, grid.CellToWorld(cell));
        inventory.Notify(crop != null ? $"Đã gieo: {crop.displayName}" : "Đã bón phân");
        return true;
    }

    private bool Harvest(Vector3Int cell)
    {
        if (grid == null || inventory == null || inventory.IsOpen ||
            !grid.TryHarvest(cell, out var harvest)) return false;
        int extra = inventory.Add(harvest.Item, harvest.Count);
        if (extra > 0)
            WorldItem.Spawn(harvest.Item, extra, grid.CellToWorld(cell), grid.gameObject.scene);
        // Một lần hái là một hành động, bất kể sản lượng và chỗ trống trong túi.
        events?.Farm(FarmAction.Harvest, harvest.Item);
        if (audio != null) audio.PlayAt(WorldSound.Harvest, grid.CellToWorld(cell));
        return true;
    }
}
