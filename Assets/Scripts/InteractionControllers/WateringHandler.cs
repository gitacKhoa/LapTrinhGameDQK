using UnityEngine;

public sealed class WateringHandler
{
    private readonly GridManager grid;
    private readonly PlayerAnimationController animation;
    private readonly JournalEvents events;

    public WateringHandler(GridManager grid, PlayerAnimationController animation, JournalEvents events = null)
    {
        this.grid = grid;
        this.animation = animation;
        this.events = events;
    }

    public bool Execute(Vector3Int cell)
    {
        if (grid == null || animation == null || !grid.CanWater(cell)) return false;
        return animation.TryPlayAction(PlayerAnimationController.Anim.Water, 0.5f, () =>
        {
            if (grid != null && grid.WaterTilledCell(cell))
            {
                var crop = grid.GetTileState(cell).Crop;
                events?.Farm(FarmAction.Water, crop != null ? crop.seedItem : null);
            }
        });
    }
}
