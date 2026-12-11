// Lưu kích thước, độ lệch hình ảnh và ô gốc của một object đã đặt. Báo cho lưới khi object được bật, tắt
// hoặc đổi ô.

using UnityEngine;



[DisallowMultipleComponent]
public class ObjectPlacementData : MonoBehaviour
{
    public static event System.Action<ObjectPlacementData> PlacementChanged;
    [Header("Footprint")]
    [Min(1)] public int width = 1;
    [Min(1)] public int height = 1;

    [Header("Placement")]
    public Vector3 visualOffset = Vector3.zero;

    [Header("Runtime Placement Data")]
    [SerializeField, HideInInspector]
    private Vector3Int bottomLeftCell;

    [SerializeField, HideInInspector]
    private bool hasPlacementCell;  

    public Vector3Int BottomLeftCell => bottomLeftCell;
    public bool HasPlacementCell => hasPlacementCell;

    void OnEnable() => PlacementChanged?.Invoke(this);
    void OnDisable() => PlacementChanged?.Invoke(this);

    public void SetPlacementCell(Vector3Int cell)
    {
        bottomLeftCell = cell;
        hasPlacementCell = true;
        PlacementChanged?.Invoke(this);
    }
}
