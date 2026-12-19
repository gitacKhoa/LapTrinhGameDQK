// Định nghĩa dữ liệu loài vật nuôi, gồm thức ăn, sản phẩm, chu kỳ cho sản phẩm, giá mua và tài nguyên hiển
// thị.

using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Animal Data", fileName = "Animal_")]
public class AnimalData : ScriptableObject
{
    public string id;               // chicken, cow, sheep, duck
    public string displayName;
    public ItemData product;        // egg, milk, wool...
    [Min(1), Tooltip("Số ngày giữa hai lần thu. Vật nuôi mới bắt có thể thu ngay.")]
    public int productIntervalDays = 1;
    [SerializeField, Min(1), Tooltip("Sản lượng mỗi con khi thu một lần.")]
    private int productAmount = 1;
    public int ProductIntervalDays => Mathf.Max(1, productIntervalDays);
    public int ProductAmount => Mathf.Max(1, productAmount);
    public ItemData feedItem;
    [SerializeField, Range(1, 3)] private int wheatToCapture = 1;
    public int CaptureCost => Mathf.Clamp(wheatToCapture, 1, 3);
    public int buyPrice;
    public Sprite portrait;         // icon cửa hàng (bổ sung ở Giai đoạn 4)
    public RuntimeAnimatorController animator;  // gán ở Giai đoạn 4
}
