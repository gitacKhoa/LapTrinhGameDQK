using UnityEngine;

public sealed class HoeHandler
{
    private readonly GridManager grid;
    private readonly JournalEvents events;

    public HoeHandler(GridManager grid, JournalEvents events = null)
    {
        this.grid = grid;
        this.events = events;
    }

    public bool Execute(Vector3Int cell, PlayToolAction play)
    {
        if (grid == null || !grid.CanTill(cell)) return false;
        return play(PlayerAnimationController.Anim.Hoe, () =>
        {
            if (grid != null && grid.TillCell(cell)) events?.Farm(FarmAction.Till);
        });
    }
}
