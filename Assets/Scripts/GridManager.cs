// Quản lý lưới canh tác: tra object và vật cản tại từng ô, xác định ô có thể cuốc hoặc tưới, cập nhật tile
// đất và độ ướt.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    [SerializeField] Grid grid;
    [SerializeField] Tilemap groundTilemap;
    [SerializeField] Tilemap soilTilemap;
    [SerializeField] TileBase tilledTile;
    [SerializeField] List<TileBase> tillableGroundTiles = new();
    [SerializeField] LayerMask blockingLayers;
    [SerializeField] Tilemap[] blockingTilemaps = {};
    [SerializeField] Transform objectsRoot;

    readonly Dictionary<Vector3Int, TileState> tileStates = new();
    readonly PlacedObjectIndex placedObjects = new();

    [Header("TilledTile")]
    [SerializeField] private TileBase tilledRuleTile;

    [Header("Blocking Objects")]
    [SerializeField] private LayerMask blockingLayers;

    // Chỉ lưu trạng thái những ô đã có thay đổi
    [Header("Object Placement")]
    [SerializeField] private Transform objectsRoot;

    private Dictionary<Vector3Int, TileState> tileStates = new();

    private List<ObjectPlacementData> placementObjects = new();

    private HashSet<Vector3Int> occupiedCells = new();

    //BIEN PUBLIC 

    private void Awake()
    {
        if (grid == null)
            grid = GetComponent<Grid>();

        Tilemap[] tilemaps = GetComponentsInChildren<Tilemap>(true);

        foreach (Tilemap tilemap in tilemaps)
        {
            switch (tilemap.gameObject.name)
            {
                case "Ground":
                    groundTilemap = tilemap;
                    break;

                case "Soil":
                    soilTilemap = tilemap;
                    break;
            }
        }
    }
    private void Start()
    {
        if (assigned != null && assigned.IsReady) return assigned;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<GridManager>())
                if (candidate.IsReady) return candidate;
        return null;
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
        if (grid == null || placed.gameObject.scene != gameObject.scene ||
            (placed.gameObject.hideFlags & HideFlags.HideAndDontSave) != 0) return;
        if (objectsRoot == null || placed.transform.IsChildOf(objectsRoot) ||
            placed.TryGetComponent<CellInteraction>(out _))
            placedObjects.Update(placed, grid);
    }

    public bool TryGetPlacedObject(Vector3Int cell, out ObjectPlacementData placed) =>
        placedObjects.TryGet(cell, out placed);

    public bool IsOccupiedByObject(Vector3Int cell) => TryGetPlacedObject(cell, out _);
    public Vector3Int WorldToCell(Vector3 position) => grid.WorldToCell(position);
    public Vector3 CellToWorld(Vector3Int cell) => grid.GetCellCenterWorld(cell);
    public TileBase GetGroundTile(Vector3Int cell) => groundTilemap.GetTile(cell);
    public TileBase GetSoilTile(Vector3Int cell) => soilTilemap != null ? soilTilemap.GetTile(cell) : null;
    public bool IsTilled(Vector3Int cell) => GetSoilTile(cell) != null;

    public bool IsTillableGround(Vector3Int cell)
    {
        var tile = GetGroundTile(cell);
        return tile != null && tillableGroundTiles.Contains(tile);
    }

    public bool IsBlocked(Vector3Int cell)
    {
        if (IsOccupiedByObject(cell)) return true;
        foreach (var map in blockingTilemaps)
            if (map != null && map.HasTile(cell)) return true;
        return Physics2D.OverlapPoint(CellToWorld(cell), blockingLayers) != null;
    }

    public TileState GetTileState(Vector3Int cell) =>
        tileStates.TryGetValue(cell, out var state) ? state : default;

    public void SetTileState(Vector3Int cell, TileState state) => tileStates[cell] = state;

    public bool CanTill(Vector3Int cell) =>
        tilledTile != null && !IsTilled(cell) && IsTillableGround(cell) && !IsBlocked(cell);

    public bool CanWater(Vector3Int cell) =>
        IsTilled(cell) && !GetTileState(cell).IsWet && !IsBlocked(cell);

    public void TillNewCell(Vector3Int cell)
    {
        if (CanTill(cell)) TillCell(cell, tilledTile);
    }

    public void WaterCell(Vector3Int cell)
    {
        if (!CanWater(cell)) return;
        var state = GetTileState(cell);
        state.IsTilled = true;
        state.IsWet = true;
        SetTileState(cell, state);
        soilTilemap.SetTileFlags(cell, soilTilemap.GetTileFlags(cell) & ~TileFlags.LockColor);
        soilTilemap.SetColor(cell, new Color(0.65f, 0.68f, 0.75f));
    }

    // Cuốc đất
    // TUONG TAC VOI CELL
    public bool TillCell(Vector3Int cell)
    {
        if (IsBlocked(cell)) return false;
        bool till = !IsTilled(cell);
        if (till && (tilledRuleTile == null || !IsTillableGround(cell))) return false;
        EnsureSoilLayer();
        soilTilemap.SetTile(cell, till ? tilledRuleTile : null);
        var state = GetTileState(cell);
        state.IsTilled = till;
        state.IsWet = false;
        SetTileState(cell, state);
        return true;
    }

    public bool WaterTilledCell(Vector3Int cell)
    {
        if (!IsTilled(cell))
            return false;

        TileState state = GetTileState(cell);

        if (state.IsWet)
            return false;

        state.IsWet = true;

        SetTileState(cell, state);

        return true;
    }

    public void WaterCell(Vector3Int cell)
    {
        
    }

}
