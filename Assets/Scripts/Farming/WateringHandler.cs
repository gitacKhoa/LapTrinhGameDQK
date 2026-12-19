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

    public bool Execute(Vector3Int cell, PlayToolAction play, bool expanded = false)
    {
        if (grid == null || !grid.CanWater(cell)) return false;
        return play(PlayerAnimationController.Anim.Water, () =>
        {
            if (grid == null || !grid.WaterTilledCell(cell)) return false;
            var crop = grid.GetTileState(cell).Crop;
            events?.Farm(FarmAction.Water, crop != null ? crop.seedItem : null);
            if (expanded)
            {
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        if (x == 0 && y == 0) continue;
                        var neighbor = cell + new Vector3Int(x, y, 0);
                        if (grid.WaterTilledCell(neighbor))
                            events?.Farm(FarmAction.Water, grid.GetTileState(neighbor).Crop?.seedItem);
                    }
            }
            if (audio != null) audio.PlayAt(WorldSound.Water, grid.CellToWorld(cell));
            return true;
        });
    }
}
