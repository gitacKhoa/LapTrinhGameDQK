using UnityEngine;

public sealed class WateringHandler
{
    private readonly GridManager grid;
    private readonly JournalEvents events;

    public WateringHandler(GridManager grid, JournalEvents events = null)
    {
        this.grid = grid;
        this.events = events;
    }

    public bool Execute(Vector3Int cell, PlayToolAction play)
    {
        if (grid == null || !grid.CanWater(cell)) return false;
        return play(PlayerAnimationController.Anim.Water, () =>
        {
            if (grid != null && grid.WaterTilledCell(cell))
            {
                var crop = grid.GetTileState(cell).Crop;
                events?.Farm(FarmAction.Water, crop != null ? crop.seedItem : null);
            }
        });
    }
}
