using System;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(ObjectPlacementData))]
public sealed class Sprinkler : MonoBehaviour
{
    internal const string ItemId = "sprinkler";
    internal const int Capacity = 2;
    private const int PlotLimit = 10;
    private static readonly Vector3Int[] Offsets = CreateOffsets();
    private GridManager grid;
    private SpriteRenderer visual;
    private InventoryCatalog catalog;
    internal Vector3Int Cell { get; private set; }
    internal int DaysLeft { get; private set; }

    private static Vector3Int[] CreateOffsets()
    {
        var result = new Vector3Int[24];
        int index = 0;
        for (int y = -2; y <= 2; y++)
            for (int x = -2; x <= 2; x++)
                if (x != 0 || y != 0) result[index++] = new Vector3Int(x, y, 0);
        Array.Sort(result, (a, b) =>
        {
            int distance = a.sqrMagnitude.CompareTo(b.sqrMagnitude);
            if (distance != 0) return distance;
            return a.y == b.y ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
        });
        return result;
    }

    internal void Initialize(GridManager owner, Vector3Int cell, int days)
    {
        grid = owner;
        Cell = cell;
        DaysLeft = days;
        GetComponent<ObjectPlacementData>().SetPlacementCell(cell);
        catalog = InventoryCatalog.Instance;
        visual = GetComponent<SpriteRenderer>();
        visual.sortingLayerName = "Entities";
        ShowState();
    }

    internal bool Refill()
    {
        if (DaysLeft == Capacity) return false;
        DaysLeft = Capacity;
        ShowState();
        Irrigate();
        return true;
    }

    internal void EndDay()
    {
        if (DaysLeft == 0) return;
        DaysLeft--;
        ShowState();
        Irrigate();
    }

    internal void Irrigate()
    {
        if (DaysLeft == 0) return;
        int covered = 0;
        foreach (var offset in Offsets)
        {
            var plot = Cell + offset;
            if (!grid.IsTilled(plot) || grid.IsBlocked(plot)) continue;
            grid.WaterTilledCell(plot);
            // Ô đã ướt vẫn nằm trong mười ô được phục vụ.
            if (++covered == PlotLimit) break;
        }
    }

    private void ShowState()
    {
        enabled = DaysLeft > 0;
        visual.sprite = enabled ? catalog.sprinklerActiveA : catalog.GetItem(ItemId).icon;
    }

    private void Update()
    {
        visual.sprite = Mathf.FloorToInt(Time.time * 4f) % 2 == 0 ?
            catalog.sprinklerActiveA : catalog.sprinklerActiveB;
    }
}
