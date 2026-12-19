using UnityEngine;

public sealed class HoeHandler
{
    private readonly GridManager grid;
    private readonly JournalEvents events;
    private readonly PlayerAudio audio;

    public HoeHandler(GridManager grid, JournalEvents events = null, PlayerAudio audio = null)
    {
        this.grid = grid;
        this.events = events;
        this.audio = audio;
    }

    public bool Execute(Vector3Int cell, PlayToolAction play)
    {
        if (grid == null || !grid.CanTill(cell)) return false;
        return play(PlayerAnimationController.Anim.Hoe, () =>
        {
            if (grid == null || !grid.TillCell(cell)) return false;
            events?.Farm(FarmAction.Till);
            if (audio != null) audio.PlayAt(WorldSound.Till, grid.CellToWorld(cell));
            return true;
        });
    }
}
