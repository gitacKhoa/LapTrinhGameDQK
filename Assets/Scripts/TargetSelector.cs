
using UnityEngine;

public class TargetSelector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private PlayerInteraction playerInteraction;

    //public Vector3Int TargetCell { get; private set; }

    private void OnEnable()
    {
        if (playerInteraction != null)
        {
        }
    }

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void UpdatePosition(Vector3Int TargetCell)
    {


        // Hiện hoặc ẩn khung chọn
        highlight.enabled = true;

                highlight.transform.position =
                    gridManager.CellToWorld(TargetCell);
                highlight.color = Color.green;

            //highlight.transform.position =
            //    gridManager.CellToWorld(TargetCell);
            //highlight.color = Color.red;

        

    }

    public void UpdateTarget()
    {

    }
}
