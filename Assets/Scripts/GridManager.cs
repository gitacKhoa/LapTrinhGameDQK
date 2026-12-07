
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap soilTilemap;

    [Header("Tillable Ground")]
    [SerializeField] private List<TileBase> tillableGroundTiles;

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
        RefreshPlacementObjects();
        occupiedCells.Clear();
        RebuildOccupiedCells();
    }

    public void RefreshPlacementObjects()
    {
        placementObjects.Clear();

        if (objectsRoot == null)
            return;

        placementObjects.AddRange(
            objectsRoot.GetComponentsInChildren<ObjectPlacementData>(true)
        );
    }


    // TẠO LẠI danh sách ô bị chiếm bởi các object
    private void RebuildOccupiedCells()
    {
        occupiedCells.Clear();

        foreach (ObjectPlacementData data in placementObjects)
        {
            if (data == null ||
                !data.gameObject.scene.IsValid())
                continue;

            if ((data.gameObject.hideFlags &
                 HideFlags.HideAndDontSave) != 0)
                continue;

            int width = Mathf.Max(1, data.width);
            int height = Mathf.Max(1, data.height);

            Vector3Int bottomLeft;

            if (data.HasPlacementCell)
            {
                bottomLeft = data.BottomLeftCell;
            }
            else
            {
                // XU LI CAC OBJECT CHUA CO CELL
                Vector3 offset = new Vector3(
                    (width - 1) * 0.5f * grid.cellSize.x,
                    (height - 1) * 0.5f * grid.cellSize.y,
                    0
                );

                Vector3 bottomLeftWorld =
                    data.transform.position
                    - data.visualOffset
                    - offset;

                bottomLeft = grid.WorldToCell(bottomLeftWorld);
            }

            AddFootprintToOccupied(
                bottomLeft,
                width,
                height
            );
        }
    }


    private void AddFootprintToOccupied(
    Vector3Int bottomLeft,
    int width,
    int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                occupiedCells.Add(
                    bottomLeft + new Vector3Int(x, y, 0)
                );
            }
        }
    }
    public bool IsOccupiedByObject(Vector3Int cell)
    {
        if (occupiedCells.Contains(cell))
        {
            return true;
        }

        else return false;
    }

    // World position -> Cell position
    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        return grid.WorldToCell(worldPosition);
    }

    // Cell position -> World position
    public Vector3 CellToWorld(Vector3Int cell)
    {
        return grid.GetCellCenterWorld(cell);
    }

    // Kiểm tra ô có tile nền hay không
    public TileBase GetGroundTile(Vector3Int cell)
    {
        return groundTilemap.GetTile(cell);
    }

    // Kiểm tra ô có đất cày hay không
    public TileBase GetSoilTile(Vector3Int cell)
    {
        return soilTilemap.GetTile(cell);
    }

    public bool IsTilled(Vector3Int cell)
    {
        return soilTilemap.HasTile(cell);
    }

    // Kiểm tra loại nền có thể cuốc
    public bool IsTillableGround(Vector3Int cell)
    {
        TileBase ground = GetGroundTile(cell);

        if (ground == null)
            return false;

        return tillableGroundTiles.Contains(ground);
    }

    // Kiểm tra có vật cản tại ô hay không
    public bool IsBlocked(Vector3Int cell)
    {
        // Kiểm tra footprint của object
        if (IsOccupiedByObject(cell))
        {
            Debug.Log($"Cell {cell} is occupied by an object.");
            return true;
            

        }

        // Kiểm tra các vật cản khác bằng Collider
        Vector3 center = CellToWorld(cell);

        Collider2D hit = Physics2D.OverlapPoint(
            center,
            blockingLayers
        );

        return hit != null;
    }

    // Đọc trạng thái ô
    public TileState GetTileState(Vector3Int cell)
    {
        if (tileStates.TryGetValue(cell, out TileState state))
            return state;

        return new TileState();
    }

    // Cập nhật trạng thái ô
    public void SetTileState(Vector3Int cell, TileState state)
    {
        tileStates[cell] = state;
    }

    // Cuốc đất
    // TUONG TAC VOI CELL
    public bool TillCell(Vector3Int cell)
    {
        if (IsBlocked(cell))
            return false;

        // Đã cày thì cuốc lại để trả về nền ban đầu
        if (IsTilled(cell))
        {
            soilTilemap.SetTile(cell, null);

            TileState state = GetTileState(cell);
            state.IsTilled = false;
            state.IsWet = false;

            SetTileState(cell, state);
            return true;
        }

        // Chưa cày: kiểm tra nền có cho phép cuốc không
        if (!IsTillableGround(cell))
            return false;

        soilTilemap.SetTile(cell, tilledRuleTile);

        TileState newState = GetTileState(cell);
        newState.IsTilled = true;
        newState.IsWet = false;

        SetTileState(cell, newState);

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
