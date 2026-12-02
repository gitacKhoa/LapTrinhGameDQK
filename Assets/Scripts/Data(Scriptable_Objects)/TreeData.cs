// Định nghĩa dữ liệu dùng chung của một loại cây gỗ, gồm tên, máu tối đa, kích thước chiếm ô và sprite theo
// giai đoạn.

using UnityEngine;

[CreateAssetMenu(menuName = "Data/Tree")]
public class TreeData : ScriptableObject
{
    public string treeName;

    public int maxHealth;

    [Header("Rơi vật phẩm")]
    public ItemData dropItem;
    [Min(1)] public int dropAmount = 1;

    public Vector2Int footprintSize;

    public Sprite[] growthSprites;
}
