using UnityEngine;

public class TargetSelector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private PlayerInteraction playerInteraction;

    public Vector3Int TargetCell { get; private set; }

    public static bool TryGetPointerCell(GridManager grid, Camera camera, out Vector3Int cell)
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (highlight != null)
            highlight.enabled = false;

        gridManager = FindAnyObjectByType<GridManager>();
    }

    void Start()
    {
        gridManager = GridManager.FindForScene(gameObject.scene, gridManager);
        if (mainCamera == null) mainCamera = Camera.main;
        if (player == null) player = GameObject.FindGameObjectWithTag("Player")?.transform;
        interactions = new PlayerInteraction(gridManager);
    }

    public void UpdateTarget()
    {
        if (gridManager == null || mainCamera == null || highlight == null)
            return;

        // Lấy vị trí chuột trên màn hình
        Vector3 mousePosition = Input.mousePosition;

        // Chuyển Screen Space sang World Space
        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(mousePosition);

        // Chuyển World Position thành Cell Position
        TargetCell = gridManager.WorldToCell(worldPosition);

        // Cập nhật vị trí khung chọn
        UpdatePosition(TargetCell);
    }

    private void UpdatePosition(Vector3Int targetCell)
    {
        // Kiểm tra ô đất có tồn tại không
        if (gridManager.GetGroundTile(targetCell) == null)
        {
            highlight.enabled = false;
            return;
        }

        highlight.enabled = true;

        highlight.transform.position =
            gridManager.CellToWorld(targetCell);

        highlight.color = Color.green;
    }
}