// Định nghĩa tầm tương tác theo ô và chọn hành động cho ô được nhắm. Ưu tiên object trên ô, sau đó mới xét
// tưới hoặc cuốc đất.

using UnityEngine;
using Anim = CharacterAnimDriver.Anim;

public sealed class PlayerInteraction
{
    public const int ReachInCells = 3;
    readonly GridManager grid;

    public PlayerInteraction(GridManager grid) => this.grid = grid;

    public static bool InReach(Vector3Int origin, Vector3Int target)
    {
        double dx = (double)target.x - origin.x;
        double dy = (double)target.y - origin.y;
        return dx * dx + dy * dy <= ReachInCells * ReachInCells;
    }

    public bool TryResolve(Vector3Int cell, out ResolvedInteraction interaction)
    {
        interaction = default;
        if (grid.TryGetPlacedObject(cell, out var placed))
        {
            if (!placed.TryGetComponent<CellInteraction>(out var target) || !target.Available)
                return false;
            interaction = new ResolvedInteraction(grid, cell, target.Animation, target);
            return true;
        }
        if (grid.CanWater(cell))
            interaction = new ResolvedInteraction(grid, cell, Anim.Water);
        else if (grid.CanTill(cell))
            interaction = new ResolvedInteraction(grid, cell, Anim.Hoe);
        else return false;
        return true;
    }
}
