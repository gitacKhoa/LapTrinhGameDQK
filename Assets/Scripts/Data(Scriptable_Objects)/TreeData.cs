// Định nghĩa dữ liệu dùng chung của một loại cây gỗ, gồm tên, máu tối đa, kích thước chiếm ô và sprite theo
// giai đoạn.

using UnityEngine;

[CreateAssetMenu(menuName = "Data/Tree")]
public class TreeData : ScriptableObject
{
    public string treeName;

    public int maxHealth;

    public Vector2Int footprintSize;

    public Sprite[] growthSprites;

    [Header("Vật phẩm rơi khi chặt cây")]
    [Tooltip("Để trống để dùng gỗ (wood).")]
    public ItemData dropItem;
    [Min(0)] public int dropCount = DefaultDropCount;

    public const int DefaultDropCount = 3;
}
