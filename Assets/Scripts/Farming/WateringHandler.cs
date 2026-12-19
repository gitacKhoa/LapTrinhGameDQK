using UnityEngine;

public sealed class WateringHandler
{
    private readonly GridManager grid;
    private readonly JournalEvents events;
    private readonly PlayerAudio audio;

    public WateringHandler(GridManager grid, JournalEvents events = null, PlayerAudio audio = null)
    {
        this.grid = grid;
        this.events = events;
        this.audio = audio;
    }

    public bool Execute(Vector3Int cell, PlayToolAction play)
    {
        if (grid == null || !grid.CanWater(cell)) return false;
        return play(PlayerAnimationController.Anim.Water, () =>
        {
            if (grid == null || !grid.WaterTilledCell(cell)) return false;
            var crop = grid.GetTileState(cell).Crop;
            events?.Farm(FarmAction.Water, crop != null ? crop.seedItem : null);
            if (audio != null) audio.PlayAt(WorldSound.Water, grid.CellToWorld(cell));
            return true;
        });
    }
}
