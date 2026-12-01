// Ghi nhớ ô, mục tiêu và hành động đã chọn lúc click. Khi animation chạm, kiểm tra mục tiêu rồi áp dụng tác
// động lên object hoặc đất.

using UnityEngine;
using Anim = CharacterAnimDriver.Anim;

// A click captures its cell and target. Moving the cursor cannot redirect a pending hit.
public readonly struct ResolvedInteraction
{
    readonly GridManager grid;
    readonly Vector3Int cell;
    readonly CellInteraction target;
    public Anim Animation { get; }

    public ResolvedInteraction(GridManager grid, Vector3Int cell, Anim animation, CellInteraction target = null)
    {
        this.grid = grid;
        this.cell = cell;
        this.target = target;
        Animation = animation;
    }

    public void ApplyImpact()
    {
        if (grid == null) return;
        if (!ReferenceEquals(target, null))
        {
            if (target != null && target.Available && grid.TryGetPlacedObject(cell, out var placed) &&
                placed.gameObject == target.gameObject)
                target.ApplyImpact();
        }
        else if (Animation == Anim.Hoe) grid.TillNewCell(cell);
        else if (Animation == Anim.Water) grid.WaterCell(cell);
    }
}
