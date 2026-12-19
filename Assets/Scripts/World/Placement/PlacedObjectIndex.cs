// Lập chỉ mục các ô mà mỗi object chiếm để tra được cùng một object từ bất kỳ ô nào trong vùng đó.

using System.Collections.Generic;
using UnityEngine;

public sealed class PlacedObjectIndex
{
    readonly Dictionary<Vector3Int, List<ObjectPlacementData>> byCell = new();
    readonly Dictionary<ObjectPlacementData, BoundsInt> footprints = new();

    public void Clear()
    {
        byCell.Clear();
        footprints.Clear();
    }

    public void Update(ObjectPlacementData placed, Grid grid)
    {
        if (footprints.TryGetValue(placed, out var oldBounds))
        {
            foreach (var cell in oldBounds.allPositionsWithin)
            {
                var entries = byCell[cell];
                entries.Remove(placed);
                if (entries.Count == 0) byCell.Remove(cell);
            }
            footprints.Remove(placed);
        }
        if (!placed.isActiveAndEnabled) return;

        int width = Mathf.Max(1, placed.width);
        int height = Mathf.Max(1, placed.height);
        Vector3 offset = new Vector3((width - 1) * grid.cellSize.x, (height - 1) * grid.cellSize.y) * 0.5f;
        var first = placed.HasPlacementCell ? placed.BottomLeftCell :
            grid.WorldToCell(placed.transform.position - placed.visualOffset - offset);
        var bounds = new BoundsInt(first, new Vector3Int(width, height, 1));
        footprints.Add(placed, bounds);
        foreach (var cell in bounds.allPositionsWithin)
        {
            if (!byCell.TryGetValue(cell, out var entries))
                byCell.Add(cell, entries = new List<ObjectPlacementData>());
            entries.Add(placed);
        }
    }

    public bool TryGet(Vector3Int cell, out ObjectPlacementData placed)
    {
        placed = null;
        if (!byCell.TryGetValue(cell, out var entries)) return false;
        foreach (var entry in entries)
        {
            if (entry == null || !entry.isActiveAndEnabled) continue;
            placed = entry;
            if (entry.TryGetComponent<IInteractable>(out _) ||
                entry.TryGetComponent<IDestroyable>(out _)) break;
        }
        return placed != null;
    }
}
