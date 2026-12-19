using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class GridManager : MonoBehaviour
{
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap soilTilemap;
    [SerializeField] private List<TileBase> tillableGroundTiles = new();
    [SerializeField] private Tilemap[] blockingTilemaps = {};

    [Header("Cầu gỗ")]
    [SerializeField] private Tilemap waterTilemap;
    [SerializeField] private Sprite horizontalBridge;
    [SerializeField] private Sprite verticalBridge;
    private readonly Dictionary<Vector3Int, bool> bridges = new();
    internal IReadOnlyDictionary<Vector3Int, bool> Bridges => bridges;
    internal Tilemap Ground => groundTilemap;
    internal Tilemap Water => waterTilemap;

    [Header("Canh tác")]
    [FormerlySerializedAs("tilledTile")]
    [SerializeField] private TileBase tilledRuleTile;
    [Tooltip("Số ngày liên tiếp cây không được tưới trước khi héo, tính từ lúc gieo hoặc lần tưới gần nhất.")]
    [SerializeField, Min(1)] private int dryDaysUntilWilt = TileState.DefaultDryDaysUntilWilt;
    [Tooltip("Số ngày đất liên tiếp không được tưới trước khi mất cả luống và cây. Gieo hạt không đặt lại mốc này.")]
    [SerializeField, Min(1)] private int dryDaysUntilRemoval = 3;
    [Tooltip("Số ngày sinh trưởng sau mỗi ngày được tưới.")]
    [SerializeField, Min(1)] private int growthPerWateredDay = TileState.DefaultWateredGrowth;
    [Tooltip("Số ngày sinh trưởng cộng thêm cho lần lớn tiếp theo sau khi bón phân.")]
    [SerializeField, Min(0)] private int fertilizerGrowthBonus = TileState.DefaultFertilizerBonus;
    [SerializeField] private FarmTileView.Settings tileAppearance = new();

    [Header("Blocking Objects")]
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private Transform objectsRoot;

    private readonly Dictionary<Vector3Int, TileState> tileStates = new();
    private readonly Dictionary<Vector3Int, Sprinkler> sprinklers = new();
    internal IEnumerable<Sprinkler> Sprinklers => sprinklers.Values;
    internal bool TryGetSprinkler(Vector3Int cell, out Sprinkler machine) => sprinklers.TryGetValue(cell, out machine);

    internal bool CanPlaceSprinkler(Vector3Int cell) =>
        CanTill(cell) && !bridges.ContainsKey(cell) && (waterTilemap == null || !waterTilemap.HasTile(cell));

    internal void CreateSprinkler(Vector3Int cell, int days)
    {
        var obj = new GameObject("Máy tưới Basic");
        obj.SetActive(false);
        SceneManager.MoveGameObjectToScene(obj, gameObject.scene);
        obj.transform.SetParent(objectsRoot != null ? objectsRoot : transform, true);
        obj.transform.position = CellToWorld(cell) - Vector3.up * grid.cellSize.y * 0.5f;
        var machine = obj.AddComponent<Sprinkler>();
        machine.Initialize(this, cell, days);
        sprinklers.Add(cell, machine);
        obj.SetActive(true);
    }

    internal void RemoveSprinkler(Sprinkler machine)
    {
        sprinklers.Remove(machine.Cell);
        machine.gameObject.SetActive(false);
        if (Application.isPlaying) Destroy(machine.gameObject);
        else DestroyImmediate(machine.gameObject);
    }

    internal void ClearSprinklers()
    {
        foreach (var machine in new List<Sprinkler>(sprinklers.Values)) RemoveSprinkler(machine);
    }

    private readonly HashSet<Vector3Int> authoredSoil = new();
    private readonly PlacedObjectIndex placedObjects = new();
    private readonly List<Vector3Int> activeCells = new();
    private readonly List<Collider2D> obstacles = new();
    private readonly List<Tilemap> surfaceTilemaps = new();
    private FarmTileView farmView;
    private TimeManager clock;
    private bool raining;

    private void Awake()
    {
        if (grid == null) grid = GetComponent<Grid>();
        if (grid == null) return;
        foreach (var map in grid.GetComponentsInChildren<Tilemap>(true))
        {
            if (groundTilemap == null && map.name == "Ground") groundTilemap = map;
            if (soilTilemap == null && (map.name == "Soil" || map.name == "Farm Soil"))
                soilTilemap = map;
            if (map != soilTilemap && System.Array.IndexOf(blockingTilemaps, map) < 0)
                surfaceTilemaps.Add(map);
        }

        if (tilledRuleTile == null) tilledRuleTile = InventoryCatalog.Instance.soil;
        farmView = new FarmTileView(grid, groundTilemap, soilTilemap, tilledRuleTile, tileAppearance);
        soilTilemap = farmView.Soil;
        foreach (var cell in soilTilemap.cellBounds.allPositionsWithin)
        {
            if (!soilTilemap.HasTile(cell)) continue;
            authoredSoil.Add(cell);
            SetTileState(cell, new TileState
            {
                IsTilled = true,
                IsWet = farmView.IsWetAt(cell)
            });
        }
    }

    private void OnEnable()
    {
        ObjectPlacementData.PlacementChanged += UpdatePlacement;
        RefreshPlacementObjects();
        BindClock();
    }

    // Bind again after every scene component has received Awake. The initial
    // OnDayStarted is not a day of growth, so count only completed days.
    private void Start() => BindClock();

    private void BindClock()
    {
        if (!Application.isPlaying || clock == TimeManager.Instance) return;
        UnbindClock();
        clock = TimeManager.Instance;
        if (clock == null) return;
        clock.OnDayEnded += EndDay;
        clock.Weather.OnWeatherChanged += ApplyWeather;
        ApplyWeather(clock.Weather.Current);
    }

    private void OnDisable()
    {
        ObjectPlacementData.PlacementChanged -= UpdatePlacement;
        UnbindClock();
    }

    private void UnbindClock()
    {
        if (clock == null) return;
        clock.OnDayEnded -= EndDay;
        clock.Weather.OnWeatherChanged -= ApplyWeather;
        clock = null;
        raining = false;
    }

    private void ApplyWeather(WeatherType weather)
    {
        raining = weather == WeatherType.Rainy;
        if (!raining) return;
        activeCells.Clear();
        activeCells.AddRange(tileStates.Keys);
        foreach (var cell in activeCells)
        {
            var state = tileStates[cell];
            if (state.IsWet) continue;
            state.IsWet = true;
            SetTileState(cell, state);
        }
    }

    private void OnDestroy() => farmView?.Release();
    private void EndDay(int day) => AdvanceDay();

    public void AdvanceDay()
    {
        foreach (var machine in sprinklers.Values) machine.Irrigate();
        // Only visit cultivated plots. SetTileState may remove a plot during this pass.
        activeCells.Clear();
        activeCells.AddRange(tileStates.Keys);
        foreach (var cell in activeCells)
        {
            var state = tileStates[cell];
            state.AdvanceDay(dryDaysUntilRemoval, growthPerWateredDay, fertilizerGrowthBonus);
            SetTileState(cell, state);
        }
        foreach (var machine in sprinklers.Values) machine.EndDay();
    }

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

    // Đất canh tác che mặt nền; các lớp trang trí chặn di chuyển không phải bề mặt bước chân.
    internal bool HasSurfaceTile(Vector3 position, TileBase[] tiles)
    {
        if (grid == null || tiles == null || tiles.Length == 0) return false;
        var cell = WorldToCell(position);
        if (IsTilled(cell) || GetSoilTile(cell) != null) return false;
        foreach (var map in surfaceTilemaps)
        {
            if (map == null || !map.isActiveAndEnabled) continue;
            var tile = map.GetTile(cell);
            if (tile != null && System.Array.IndexOf(tiles, tile) >= 0) return true;
        }
        return false;
    }

    public bool IsTillableGround(Vector3Int cell)
    {
        var tile = GetGroundTile(cell);
        return tile != null && tillableGroundTiles.Contains(tile);
    }

    public bool IsBlocked(Vector3Int cell) => IsBlocked(cell, false);

    private bool IsBlocked(Vector3Int cell, bool ignoreWater)
    {
        if (grid == null || IsOccupiedByObject(cell)) return true;
        foreach (var map in blockingTilemaps)
            if (map != null && (!ignoreWater || map != waterTilemap) && map.HasTile(cell)) return true;
        if (blockingLayers.value == 0) return false;
        // CameraBounds is a map-wide trigger; neither it nor the player blocks tilling.
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(blockingLayers);
        gameObject.scene.GetPhysicsScene2D().OverlapPoint(CellToWorld(cell), filter, obstacles);
        foreach (var hit in obstacles)
            if (hit.gameObject.scene == gameObject.scene && (!ignoreWater || hit.gameObject != waterTilemap.gameObject) &&
                hit.GetComponentInParent<PlayerController>() == null)
                return true;
        return false;
    }

    internal bool CanRestoreGroundObject(Vector3Int cell) =>
        grid != null && GetGroundTile(cell) != null && (waterTilemap == null || !waterTilemap.HasTile(cell));

    internal bool CanPlaceGroundObject(Vector3Int cell, Vector3 playerPosition)
    {
        if (!CanRestoreGroundObject(cell) || IsTilled(cell) || IsBlocked(cell) || WorldToCell(playerPosition) == cell)
            return false;

        // Kiểm tra cả mép ô để không đặt lên nhân vật hoặc vật nuôi.
        return gameObject.scene.GetPhysicsScene2D().OverlapBox(CellToWorld(cell),
            Vector2.one * GroundObjectWidth, 0f, new ContactFilter2D { useTriggers = false }, obstacles) == 0;
    }

    internal const float GroundObjectWidth = 0.9f;

    internal bool CanRestoreBridge(Vector3Int cell) =>
        farmView != null && waterTilemap != null && horizontalBridge != null && verticalBridge != null &&
        waterTilemap.HasTile(cell) && groundTilemap != null && groundTilemap.cellBounds.Contains(cell);

    internal bool CanPlaceBridge(Vector3Int cell) =>
        CanRestoreBridge(cell) && !bridges.ContainsKey(cell) && !IsTilled(cell) && !IsBlocked(cell, true);

    internal bool TryPlaceBridge(Vector3Int cell, Vector3 from)
    {
        if (!CanPlaceBridge(cell)) return false;
        bool alongX = bridges.ContainsKey(cell + Vector3Int.left) || bridges.ContainsKey(cell + Vector3Int.right);
        bool alongY = bridges.ContainsKey(cell + Vector3Int.up) || bridges.ContainsKey(cell + Vector3Int.down);
        var delta = CellToWorld(cell) - from;
        bool vertical = alongX != alongY ? alongY : Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
        RestoreBridge(cell, vertical);
        return true;
    }

    internal void RestoreBridge(Vector3Int cell, bool vertical)
    {
        bridges.Add(cell, vertical);
        // Giữ RuleTile nước để các ô bên cạnh không tự đổi thành bờ.
        waterTilemap.SetColliderType(cell, Tile.ColliderType.None);
        farmView.DrawBridge(cell, vertical ? verticalBridge : horizontalBridge);
    }

    internal void ClearBridges()
    {
        foreach (var cell in bridges.Keys)
        {
            farmView.DrawBridge(cell, null);
            waterTilemap.RefreshTile(cell);
        }
        bridges.Clear();
    }

    internal void SyncBridgeColliders()
    {
        // Khi tiếp tục giữa cầu, mở lối trước bước vật lý đầu tiên của nhân vật.
        if (waterTilemap != null && waterTilemap.TryGetComponent<TilemapCollider2D>(out var collider) &&
            collider.hasTilemapChanges)
            collider.ProcessTilemapChanges();
    }

    public TileState GetTileState(Vector3Int cell) =>
        tileStates.TryGetValue(cell, out var state) ? state : default;

    internal IReadOnlyDictionary<Vector3Int, TileState> Cultivated => tileStates;

    // Chỉ kiểm tra bản đồ gốc: vật cản đang có có thể đã bị phá trong bản lưu.
    internal bool CanRestorePlot(Vector3Int cell, int dryDays) =>
        farmView != null && tilledRuleTile != null && dryDays >= 0 &&
        (authoredSoil.Contains(cell) || IsTillableGround(cell));

    internal void RestorePlot(Vector3Int cell, TileState state)
    {
        // Đổi tốc độ cây/giới hạn khô không làm mất luống hay tự chuyển thêm ngày.
        int cropDryDays = state.DryDays - state.DryDaysAtSowing;
        state.DryDays = Mathf.Min(state.DryDays, dryDaysUntilRemoval - 1);
        state.DryDaysAtSowing = Mathf.Max(0, state.DryDays - cropDryDays);
        if (state.HasCrop) state.DaysGrown = Mathf.Min(state.DaysGrown, state.Crop.TotalDaysToReady);
        SetTileState(cell, state);
    }

    internal void ClearPlots()
    {
        foreach (var cell in tileStates.Keys) farmView.Draw(cell, default);
        tileStates.Clear();
    }

    public bool SetTileState(Vector3Int cell, TileState state)
    {
        if (farmView == null || (state.IsTilled && tilledRuleTile == null)) return false;
        state.RefreshMoisture(dryDaysUntilWilt);
        if (state.IsTilled) tileStates[cell] = state;
        else tileStates.Remove(cell);
        farmView.Draw(cell, state);
        return true;
    }

    public bool CanTill(Vector3Int cell) =>
        soilTilemap != null && tilledRuleTile != null && !IsTilled(cell) &&
        IsTillableGround(cell) && !IsBlocked(cell);

    public bool CanWater(Vector3Int cell) =>
        IsTilled(cell) && !GetTileState(cell).IsWet && !IsBlocked(cell);

    public void TillNewCell(Vector3Int cell) => TillCell(cell);
    public void WaterCell(Vector3Int cell) => WaterTilledCell(cell);

    public bool TillCell(Vector3Int cell)
    {
        if (!CanTill(cell) || !SetTileState(cell, new TileState { IsTilled = true, IsWet = raining })) return false;
        for (int y = -2; y <= 2; y++)
            for (int x = -2; x <= 2; x++)
                if (sprinklers.TryGetValue(cell + new Vector3Int(x, y, 0), out var machine))
                    machine.Irrigate();
        return true;
    }

    public bool WaterTilledCell(Vector3Int cell)
    {
        if (!CanWater(cell)) return false;
        var state = GetTileState(cell);
        state.IsWet = true;
        return SetTileState(cell, state);
    }

    public bool CanPlant(Vector3Int cell, CropData crop)
    {
        var state = GetTileState(cell);
        return state.IsTilled && !state.HasCrop && crop != null && crop.seedItem != null &&
               crop.harvestItem != null && crop.TotalDaysToReady > 0 && !IsBlocked(cell);
    }

    public bool TryPlant(Vector3Int cell, CropData crop)
    {
        if (!CanPlant(cell, crop)) return false;
        var state = GetTileState(cell);
        state.Crop = crop;
        state.DaysGrown = 0;
        state.DryDaysAtSowing = state.DryDays;
        return SetTileState(cell, state);
    }

    public bool CanFertilize(Vector3Int cell)
    {
        var state = GetTileState(cell);
        return state.IsTilled && !state.HasFertilizer && !IsBlocked(cell) &&
               (!state.HasCrop || state.DaysGrown < state.Crop.TotalDaysToReady);
    }

    public bool TryFertilize(Vector3Int cell)
    {
        if (!CanFertilize(cell)) return false;
        var state = GetTileState(cell);
        state.HasFertilizer = true;
        return SetTileState(cell, state);
    }

    public bool TryHarvest(Vector3Int cell, out ItemStack harvest)
    {
        harvest = default;
        var state = GetTileState(cell);
        if (!state.IsReady || IsBlocked(cell)) return false;
        var crop = state.Crop;
        if (crop.harvestItem == null) return false;
        int min = Mathf.Max(1, crop.harvestYield.x);
        int max = Mathf.Max(min, crop.harvestYield.y);
        state.Crop = crop.regrows ? crop : null;
        state.DaysGrown = crop.regrows ? Mathf.Max(0, crop.TotalDaysToReady - Mathf.Max(1, crop.regrowDays)) : 0;
        if (!SetTileState(cell, state)) return false;
        harvest = new ItemStack(crop.harvestItem, Random.Range(min, max + 1));
        return true;
    }
}
