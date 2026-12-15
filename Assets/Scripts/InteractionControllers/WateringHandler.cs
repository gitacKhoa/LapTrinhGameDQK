using UnityEngine;

public sealed class WateringHandler
{
    private readonly GridManager grid;
    private readonly PlayerAnimationController animation;

    public WateringHandler(GridManager grid, PlayerAnimationController animation)
    {
        this.grid = grid;
        this.animation = animation;
    }

    public bool Execute(Vector3Int cell)
    {
        if (grid == null || animation == null || !grid.CanWater(cell)) return false;
        return animation.TryPlayAction(PlayerAnimationController.Anim.Water, 0.5f, () =>
        {
            if (grid != null) grid.WaterTilledCell(cell);
        });
    }
}
