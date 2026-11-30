
using UnityEngine;

public class TargetSelector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SpriteRenderer highlight;

    public Vector3Int TargetCell { get; private set; }

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        UpdateTarget();
    }

    private void UpdateTarget()
    {

        // Lấy vị trí chuột trên màn hình
        Vector3 mouseScreenPosition = Input.mousePosition;

        // Chuyển sang tọa độ thế giới
        Vector3 mouseWorldPosition =
            mainCamera.ScreenToWorldPoint(mouseScreenPosition);

        // Chuyển sang tọa độ ô Grid
        TargetCell = gridManager.WorldToCell(mouseWorldPosition);

        // Kiểm tra ô có tile nền hay không
        bool hasGround =
            gridManager.GetGroundTile(TargetCell) != null;
        //Kiểm tra có vật cản tại ô hay không
        bool isBlocked = gridManager.IsBlocked(TargetCell);

        // Hiện hoặc ẩn khung chọn
        highlight.enabled = hasGround;


        if (!isBlocked)
        {
            if (hasGround)
            {
                highlight.transform.position =
                    gridManager.CellToWorld(TargetCell);
                highlight.color = Color.green;
            }

        }
        else
        {
            highlight.transform.position =
                gridManager.CellToWorld(TargetCell);
            highlight.color = Color.red;

        }

    }
}
