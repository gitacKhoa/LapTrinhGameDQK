using UnityEngine;

public sealed class HoeHandler
{
    private readonly GridManager grid;
    private readonly PlayerAnimationController animation;

    public HoeHandler(GridManager grid, PlayerAnimationController animation)
    {
        this.grid = grid;
        this.animation = animation;
    }

    public bool Execute(Vector3Int cell)
    {
        if (grid == null || animation == null || !grid.CanTill(cell)) return false;
        return animation.TryPlayAction(PlayerAnimationController.Anim.Hoe, 0.5f, () =>
        {
            if (grid != null) grid.TillCell(cell);
        });
    }
}
