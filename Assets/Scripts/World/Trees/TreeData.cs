using UnityEngine;

// Dùng chung cho các cây cùng mẫu. Diện tích trên lưới thuộc ObjectPlacementData.
[CreateAssetMenu(menuName = "Data/Tree")]
public class TreeData : ScriptableObject
{
    public string treeName;
    [Min(1), Tooltip("Số nhát chặt phụ thuộc vào Max Health và Axe Damage của Interaction Config.")]
    public int maxHealth = 1;
    [Tooltip("Sprite thân/tán theo giai đoạn. Để trống để giữ hình trên prefab.")]
    public Sprite[] growthSprites;

    [Header("Vật phẩm rơi khi chặt cây")]
    [Tooltip("Để trống để dùng vật phẩm rơi mặc định trong Inventory Catalog.")]
    public ItemData dropItem;
    [Min(0)] public int dropCount;

    [Header("Phản hồi khi chặt")]
    [SerializeField, Min(0f)] private float hitDuration = 0.22f;
    [SerializeField, Min(0f)] private float hitAngle = 3f;
    [SerializeField, Min(0f)] private float fallDuration = 0.38f;
    [SerializeField, Range(-180f, 180f)] private float fallAngle = -85f;

    internal float HitDuration => hitDuration;
    internal float HitAngle => hitAngle;
    internal float FallDuration => fallDuration;
    internal float FallAngle => fallAngle;
}
