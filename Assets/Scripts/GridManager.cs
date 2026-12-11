// Quản lý lưới canh tác: tra object và vật cản tại từng ô, xác định ô có thể cuốc hoặc tưới, cập nhật tile
// đất và độ ướt.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class GridManager : MonoBehaviour
{
    [SerializeField] Grid grid;
    [SerializeField] Tilemap groundTilemap;
    [SerializeField] Tilemap soilTilemap;
    [SerializeField] List<TileBase> tillableGroundTiles = new();
    [SerializeField] Tilemap[] blockingTilemaps = {};

    readonly Dictionary<Vector3Int, TileState> tileStates = new();
    readonly PlacedObjectIndex placedObjects = new();

    [Header("TilledTile")]
    [FormerlySerializedAs("tilledTile")]
    [SerializeField] private TileBase tilledRuleTile;

    [Header("Blocking Objects")]
    [SerializeField] private LayerMask blockingLayers;

    // Chỉ lưu trạng thái những ô đã có thay đổi
    [Header("Object Placement")]
    [SerializeField] private Transform objectsRoot;


    private static readonly Color WetSoilColor = new Color(0.65f, 0.68f, 0.75f);

    private void Awake()
    {
        if (grid == null)
            grid = GetComponent<Grid>();

        Tilemap[] tilemaps = GetComponentsInChildren<Tilemap>(true);

        foreach (Tilemap tilemap in tilemaps)
        {
            switch (tilemap.gameObject.name)
            {
                case "Ground" when groundTilemap == null:
                    groundTilemap = tilemap;
                    break;

                case "Soil" when soilTilemap == null:
                    soilTilemap = tilemap;
                    break;
            }
        }
        InitializeSoilState();
    }

    // Read authored soil once. Runtime queries then use state, not the rendered tile.
    private void InitializeSoilState()
    {
        if (soilTilemap == null) return;
        foreach (var cell in soilTilemap.cellBounds.allPositionsWithin)
        {
            if (!soilTilemap.HasTile(cell)) continue;
            tileStates[cell] = new TileState
            {
                IsTilled = true,
                IsWet = soilTilemap.GetColor(cell) == WetSoilColor
            };
        }
    }

    void OnEnable()
    {
        ObjectPlacementData.PlacementChanged += UpdatePlacement;
        RefreshPlacementObjects();
    }

    void OnDisable() => ObjectPlacementData.PlacementChanged -= UpdatePlacement;

    public void RefreshPlacementObjects()
    {
        placedObjects.Clear();
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var placed in root.GetComponentsInChildren<ObjectPlacementData>())
                UpdatePlacement(placed);
    }

    void UpdatePlacement(ObjectPlacementData placed)
    {
        if (grid == null || placed == null || placed.gameObject.scene != gameObject.scene ||
            (placed.gameObject.hideFlags & HideFlags.HideAndDontSave) != 0) return;
        if (objectsRoot == null || placed.transform.IsChildOf(objectsRoot) ||
            placed.TryGetComponent<IInteractable>(out _) ||
            placed.TryGetComponent<IDestroyable>(out _))
            placedObjects.Update(placed, grid);
    }

    public bool TryGetPlacedObject(Vector3Int cell, out ObjectPlacementData placed) =>
        placedObjects.TryGet(cell, out placed);

    public bool IsOccupiedByObject(Vector3Int cell) => TryGetPlacedObject(cell, out _);
    public Vector3Int WorldToCell(Vector3 position) => grid.WorldToCell(position);
    public Vector3 CellToWorld(Vector3Int cell) => grid.GetCellCenterWorld(cell);
    public TileBase GetGroundTile(Vector3Int cell) => groundTilemap != null ? groundTilemap.GetTile(cell) : null;
    public TileBase GetSoilTile(Vector3Int cell) => soilTilemap != null ? soilTilemap.GetTile(cell) : null;
    public bool IsTilled(Vector3Int cell) => GetTileState(cell).IsTilled;

    public bool IsTillableGround(Vector3Int cell)
    {
        var tile = GetGroundTile(cell);
        return tile != null && tillableGroundTiles.Contains(tile);
    }

    public bool IsBlocked(Vector3Int cell)
    {
        if (grid == null) return true;
        if (IsOccupiedByObject(cell)) return true;
        foreach (var map in blockingTilemaps)
            if (map != null && map.HasTile(cell)) return true;
        return Physics2D.OverlapPoint(CellToWorld(cell), blockingLayers) != null;
    }

    public TileState GetTileState(Vector3Int cell) =>
        tileStates.TryGetValue(cell, out var state) ? state : default;

    // Exact assignment, also suitable for a later restore path. Never toggles state.
    public bool SetTileState(Vector3Int cell, TileState state)
    {
        if (soilTilemap == null || (state.IsTilled && tilledRuleTile == null)) return false;
        if (!state.IsTilled) state.IsWet = false;
        tileStates[cell] = state;
        soilTilemap.SetTile(cell, state.IsTilled ? tilledRuleTile : null);
        soilTilemap.SetTileFlags(cell, soilTilemap.GetTileFlags(cell) & ~TileFlags.LockColor);
        soilTilemap.SetColor(cell, state.IsWet ? WetSoilColor : Color.white);
        return true;
    }

    public bool CanTill(Vector3Int cell) =>
        soilTilemap != null && tilledRuleTile != null && !IsTilled(cell) &&
        IsTillableGround(cell) && !IsBlocked(cell);

    public bool CanWater(Vector3Int cell) =>
        soilTilemap != null && tilledRuleTile != null && IsTilled(cell) &&
        !GetTileState(cell).IsWet && !IsBlocked(cell);

    public void TillNewCell(Vector3Int cell)
    {
        TillCell(cell);
    }

    public void WaterCell(Vector3Int cell)
    {
        WaterTilledCell(cell);
    }

    // Cuốc đất
    // TUONG TAC VOI CELL
    public bool TillCell(Vector3Int cell)
    {
        if (!CanTill(cell)) return false;
        var state = GetTileState(cell);
        state.IsTilled = true;
        state.IsWet = false;
        return SetTileState(cell, state);
    }

    public bool WaterTilledCell(Vector3Int cell)
    {
        if (!CanWater(cell)) return false;
        var state = GetTileState(cell);
        state.IsWet = true;
        return SetTileState(cell, state);
    }



}
