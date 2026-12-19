using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Các lớp hiển thị nằm trên nền bản đồ và dưới nhân vật.
public sealed class FarmTileView
{
    public static readonly Color WetColor = new Color32(164, 171, 190, 255);

    [System.Serializable]
    internal sealed class Settings
    {
        [SerializeField] internal Color dryColor = Color.white;
        [SerializeField] internal Color wetColor = WetColor;
        [SerializeField] internal string sortingLayer = "GroundDecal";
        [SerializeField] internal int soilOrder = 1;
        [SerializeField] internal int cropOrder = 2;
        [Tooltip("Điểm neo sprite cây trong ô; bộ sprite hiện tại có pivot ở chân.")]
        [SerializeField] internal Vector3 cropAnchor = new(0.5f, 0.18f, 0f);
    }

    public Tilemap Soil { get; }
    private readonly Settings settings;
    private readonly Tilemap crops;
    private readonly Tilemap bridges;
    private readonly TileBase patch;
    private readonly Matrix4x4 fit;
    private readonly Dictionary<Sprite, Tile> stageTiles = new();

    public FarmTileView(Grid grid, Tilemap ground, Tilemap soil, TileBase patch)
        : this(grid, ground, soil, patch, new Settings()) { }

    internal FarmTileView(Grid grid, Tilemap ground, Tilemap soil, TileBase patch, Settings settings)
    {
        this.settings = settings;
        this.patch = patch;
        Soil = ConfigureMap(grid, ground, soil, "Farm Soil", settings.soilOrder);
        crops = ConfigureMap(grid, ground, null, "Farm Crops", settings.cropOrder);
        bridges = ConfigureMap(grid, ground, null, "Bridges", settings.soilOrder);
        crops.tileAnchor = settings.cropAnchor;
        fit = Matrix4x4.identity;
        if (patch is Tile tile && tile.sprite != null)
        {
            var size = tile.sprite.bounds.size;
            fit = Matrix4x4.Scale(new Vector3(grid.cellSize.x / size.x, grid.cellSize.y / size.y, 1f));
        }
    }

    private Tilemap ConfigureMap(Grid grid, Tilemap ground, Tilemap map, string name, int order)
    {
        if (map == null)
        {
            var obj = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            SceneManager.MoveGameObjectToScene(obj, grid.gameObject.scene);
            obj.transform.SetParent(grid.transform, false);
            map = obj.GetComponent<Tilemap>();
        }

        if (!map.TryGetComponent<TilemapRenderer>(out var renderer))
            renderer = map.gameObject.AddComponent<TilemapRenderer>();
        renderer.sortingLayerName = settings.sortingLayer;
        renderer.sortingOrder = order;
        if (ground != null && ground.TryGetComponent<TilemapRenderer>(out var source))
            renderer.sharedMaterial = source.sharedMaterial;
        return map;
    }

    // Nhận cả màu tưới cũ cho các ô đã vẽ sẵn trước khi đổi bảng màu.
    internal bool IsWetAt(Vector3Int cell)
    {
        var color = Soil.GetColor(cell);
        return color != settings.dryColor && (color == settings.wetColor || color == WetColor);
    }

    public void Draw(Vector3Int cell, TileState state)
    {
        if (!state.IsTilled)
        {
            crops.SetTile(cell, null);
            Soil.SetTile(cell, null);
            return;
        }

        // Crops_9 khóa màu trong asset. Chỉ mở khóa tại ô này, không sửa asset dùng chung.
        if (Soil.GetTile(cell) != patch) Soil.SetTile(cell, patch);
        Soil.RemoveTileFlags(cell, TileFlags.LockColor | TileFlags.LockTransform);
        Soil.SetTransformMatrix(cell, fit);
        Soil.SetColor(cell, state.IsWet ? settings.wetColor : settings.dryColor);
        var sprite = state.HasCrop ? state.Crop.GetSprite(state.DaysGrown, state.IsWilted) : null;
        crops.SetTile(cell, sprite != null ? GetSpriteTile(sprite) : null);
    }

    internal void DrawBridge(Vector3Int cell, Sprite sprite) =>
        bridges.SetTile(cell, sprite != null ? GetSpriteTile(sprite) : null);

    // Dùng lại một Tile cho mỗi sprite thay vì tạo GameObject cho từng ô.
    private Tile GetSpriteTile(Sprite sprite)
    {
        if (stageTiles.TryGetValue(sprite, out var tile)) return tile;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.hideFlags = HideFlags.DontSave;
        tile.name = sprite.name;
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        stageTiles.Add(sprite, tile);
        return tile;
    }

    public void Release()
    {
        foreach (var tile in stageTiles.Values)
        {
            if (Application.isPlaying) Object.Destroy(tile);
            else Object.DestroyImmediate(tile);
        }
        stageTiles.Clear();
    }
}
