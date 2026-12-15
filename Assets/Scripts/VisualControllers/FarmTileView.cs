using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Hai lớp không có collider: nền bản đồ < đất đã cuốc < cây trồng < nhân vật.
public sealed class FarmTileView
{
    public static readonly Color WetColor = new Color32(164, 171, 190, 255);
    public Tilemap Soil { get; }
    private readonly Tilemap crops;
    private readonly TileBase patch;
    private readonly Matrix4x4 fit;
    private readonly Dictionary<Sprite, Tile> stageTiles = new();

    public FarmTileView(Grid grid, Tilemap ground, Tilemap soil, TileBase patch)
    {
        this.patch = patch;
        Soil = ConfigureMap(grid, ground, soil, "Farm Soil", 1);
        crops = ConfigureMap(grid, ground, null, "Farm Crops", 2);
        // Sprites trên crops_sheet có pivot ở chân, không phải giữa như tile đất.
        crops.tileAnchor = new Vector3(0.5f, 0.18f, 0f);
        fit = Matrix4x4.identity;
        if (patch is Tile tile && tile.sprite != null)
        {
            var size = tile.sprite.bounds.size;
            fit = Matrix4x4.Scale(new Vector3(grid.cellSize.x / size.x, grid.cellSize.y / size.y, 1f));
        }
    }

    private static Tilemap ConfigureMap(Grid grid, Tilemap ground, Tilemap map, string name, int order)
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
        renderer.sortingLayerName = "GroundDecal";
        renderer.sortingOrder = order;
        if (ground != null && ground.TryGetComponent<TilemapRenderer>(out var source))
            renderer.sharedMaterial = source.sharedMaterial;
        return map;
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
        Soil.SetColor(cell, state.IsWet ? WetColor : Color.white);
        var sprite = state.HasCrop ? state.Crop.GetSprite(state.DaysGrown, state.IsWilted) : null;
        crops.SetTile(cell, sprite != null ? GetStageTile(sprite) : null);
    }

    // Dùng lại một Tile cho mỗi sprite thay vì tạo GameObject cho từng cây.
    private Tile GetStageTile(Sprite sprite)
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
