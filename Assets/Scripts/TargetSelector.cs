using UnityEngine;

public class TargetSelector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private PlayerInteraction playerInteraction;

    public Vector3Int TargetCell { get; private set; }

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (highlight != null)
            highlight.enabled = false;

        gridManager = FindAnyObjectByType<GridManager>();
    }

    private void Update()
    {
        UpdateTarget();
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