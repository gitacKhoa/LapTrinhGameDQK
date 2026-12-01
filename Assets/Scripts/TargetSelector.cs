// Chiếu vị trí con trỏ xuống lưới và tô màu ô đang nhắm theo khoảng cách tới Player và khả năng tương tác.

using UnityEngine;
using UnityEngine.InputSystem;

public class TargetSelector : MonoBehaviour
{
    [SerializeField] GridManager gridManager;
    [SerializeField] Camera mainCamera;
    [SerializeField] SpriteRenderer highlight;
    [SerializeField] Transform player;
    PlayerInteraction interactions;
    public Vector3Int TargetCell { get; private set; }

    public static bool TryGetPointerCell(GridManager grid, Camera camera, out Vector3Int cell)
    {
        cell = default;
        if (grid == null || !grid.IsReady || camera == null || Pointer.current == null) return false;
        Vector2 screen = Pointer.current.position.ReadValue();
        if (!camera.pixelRect.Contains(screen)) return false;
        var ray = camera.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.forward, grid.CellToWorld(Vector3Int.zero));
        if (!plane.Raycast(ray, out float distance)) return false;
        cell = grid.WorldToCell(ray.GetPoint(distance));
        return true;
    }

    void Start()
    {
        gridManager = GridManager.FindForScene(gameObject.scene, gridManager);
        if (mainCamera == null) mainCamera = Camera.main;
        if (player == null) player = GameObject.FindGameObjectWithTag("Player")?.transform;
        interactions = new PlayerInteraction(gridManager);
    }

    void Update()
    {
        if (highlight == null) return;
        bool found = TryGetPointerCell(gridManager, mainCamera, out var cell);
        TargetCell = cell;
        highlight.enabled = found && (gridManager.GetGroundTile(cell) != null ||
                                      gridManager.IsOccupiedByObject(cell));
        if (!highlight.enabled) return;
        highlight.transform.position = gridManager.CellToWorld(cell);
        bool reachable = player != null && PlayerInteraction.InReach(gridManager.WorldToCell(player.position), cell);
        highlight.color = reachable && interactions.TryResolve(cell, out _) ? Color.green : Color.red;
    }
}
