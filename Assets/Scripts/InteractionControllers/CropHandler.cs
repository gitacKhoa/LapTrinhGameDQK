using UnityEngine;

// Người chơi gieo, bón và thu hoạch. GridManager quyết định thay đổi nào hợp lệ.
public sealed class CropHandler
{
    private readonly GridManager grid;
    private readonly PlayerAnimationController animation;
    private readonly PlayerInventory inventory;
    private readonly JournalEvents events;

    public CropHandler(GridManager grid, PlayerAnimationController animation, PlayerInventory inventory,
        JournalEvents events = null)
    {
        this.grid = grid;
        this.animation = animation;
        this.inventory = inventory;
        this.events = events;
    }

    public bool Execute(Vector3Int cell)
    {
        if (inventory == null || inventory.IsOpen || animation == null || grid == null) return false;
        var state = grid.GetTileState(cell);
        if (!state.IsTilled) return false;
        if (state.IsReady && !grid.IsBlocked(cell))
            return animation.TryPlayAction(PlayerAnimationController.Anim.Harvest, 0.5f,
                () => Harvest(cell));

        int slot = inventory.SelectedSlot;
        var item = inventory.SelectedStack.Item;
        if (item != null && item.category == ItemCategory.Fertilizer && grid.CanFertilize(cell))
            return animation.TryPlayAction(PlayerAnimationController.Anim.Harvest, 0.5f,
                () => UseItem(cell, slot, item, null));

        var crop = InventoryCatalog.Instance.GetCrop(item);
        if (crop != null && grid.CanPlant(cell, crop))
            return animation.TryPlayAction(PlayerAnimationController.Anim.Harvest, 0.5f,
                () => UseItem(cell, slot, item, crop));

        if (!state.HasCrop) return false;
        string moisture = state.IsWilted ? "Đang héo, cần tưới" : state.IsWet ? "Đã tưới" : "Đất khô";
        string fertilizer = state.HasFertilizer ? " · Đã bón" : "";
        inventory.Notify($"{state.Crop.displayName}  {state.DaysGrown}/{state.Crop.TotalDaysToReady} ngày · {moisture}{fertilizer}");
        return true;
    }

    private void UseItem(Vector3Int cell, int slot, ItemData item, CropData crop)
    {
        // The player may switch slots or drop the stack before the contact frame.
        if (grid == null || inventory == null || inventory.IsOpen || inventory.Model[slot].Item != item) return;
        bool applied = crop != null ? grid.TryPlant(cell, crop) : grid.TryFertilize(cell);
        if (!applied) return;
        inventory.Model.Take(slot, 1);
        events?.Farm(crop != null ? FarmAction.Sow : FarmAction.Fertilize, item);
        inventory.Notify(crop != null ? $"Đã gieo: {crop.displayName}" : "Đã bón phân");
    }

    private void Harvest(Vector3Int cell)
    {
        if (grid == null || inventory == null || inventory.IsOpen ||
            !grid.TryHarvest(cell, out var harvest)) return;
        int extra = inventory.Add(harvest.Item, harvest.Count);
        if (extra > 0)
            WorldItem.Spawn(harvest.Item, extra, grid.CellToWorld(cell), grid.gameObject.scene);
        // Một lần hái là một hành động, bất kể sản lượng và chỗ trống trong túi.
        events?.Farm(FarmAction.Harvest, harvest.Item);
    }
}
