using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

internal sealed class MapView : MenuView
{
    [Serializable]
    internal struct Landmark
    {
        [SerializeField] internal string label;
        [SerializeField] internal Vector2Int cell;
    }

    [Serializable]
    internal sealed class Settings
    {
        [SerializeField] internal GridManager grid;
        [SerializeField] internal Tilemap forest;
        [SerializeField] internal Tilemap paths;
        [SerializeField] internal Landmark[] landmarks = {};
    }

    private readonly Settings settings;
    private readonly VisualElement canvas, player;
    private readonly Label coordinates;
    private Texture2D terrain;
    private Color32[] background;
    private BoundsInt bounds;

    internal MapView(VisualElement root, Settings settings, Action close) : base(root)
    {
        this.settings = settings;
        canvas = root.Q("map-terrain");
        player = root.Q("map-player");
        coordinates = root.Q<Label>("map-position");
        Listen("map-close", close);
    }

    internal bool Open(Vector3 position)
    {
        var grid = settings.grid;
        if (grid == null || grid.Ground == null || grid.Water == null) return false;
        if (terrain == null) DrawTerrain(grid);

        // Chỉ các ô cầu thay đổi giữa hai lần xem bản đồ.
        terrain.SetPixels32(background);
        foreach (var cell in grid.Bridges.Keys)
            terrain.SetPixel(cell.x - bounds.xMin, cell.y - bounds.yMin, new Color32(132, 67, 32, 255));
        terrain.Apply(false);
        var here = grid.WorldToCell(position);
        Position(player, here.x, here.y);
        coordinates.text = $"Vị trí của bạn  ({here.x}, {here.y})";
        SetOpen(true);
        return true;
    }

    private void DrawTerrain(GridManager grid)
    {
        bounds = grid.Ground.cellBounds;
        var water = grid.Water.GetTilesBlock(bounds);
        var forest = settings.forest != null ? settings.forest.GetTilesBlock(bounds) : null;
        var paths = settings.paths != null ? settings.paths.GetTilesBlock(bounds) : null;
        background = new Color32[water.Length];
        for (int i = 0; i < background.Length; i++)
            background[i] = water[i] != null ? new Color32(83, 167, 190, 255) :
                paths?[i] != null ? new Color32(251, 220, 150, 255) :
                forest?[i] != null ? new Color32(85, 150, 96, 255) : new Color32(173, 201, 117, 255);

        terrain = new Texture2D(bounds.size.x, bounds.size.y, TextureFormat.RGBA32, false)
        {
            name = "Bản đồ nông trại", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        canvas.style.backgroundImage = new StyleBackground(terrain);
        foreach (var landmark in settings.landmarks)
        {
            var label = new Label(landmark.label);
            label.AddToClassList("map-landmark");
            Position(label, landmark.cell.x, landmark.cell.y);
            canvas.Add(label);
        }
        player.BringToFront();
    }

    private void Position(VisualElement marker, int x, int y)
    {
        marker.style.left = Length.Percent(100f * (x - bounds.xMin + 0.5f) / bounds.size.x);
        marker.style.top = Length.Percent(100f * (bounds.yMax - y - 0.5f) / bounds.size.y);
    }

    public override void Dispose()
    {
        base.Dispose();
        if (terrain == null) return;
        foreach (var label in canvas.Query<Label>(className: "map-landmark").ToList())
            label.RemoveFromHierarchy();
        canvas.style.backgroundImage = StyleKeyword.None;
        UnityEngine.Object.Destroy(terrain);
    }
}
