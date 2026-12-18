using UnityEngine;

[CreateAssetMenu(fileName = "BushData", menuName = "Scriptable Objects/BushData")]
public class BushData : ScriptableObject
{
    [SerializeField, Range(0f, 1f)] private float dropChance = 1f;
    [SerializeField, Tooltip("Chọn ngẫu nhiên một hạt trong danh sách. Để trống nếu không rơi hạt.")]
    private ItemData[] seeds = System.Array.Empty<ItemData>();

    public ItemData RollSeed()
    {
        if (seeds == null || seeds.Length == 0 || dropChance <= 0f ||
            (dropChance < 1f && Random.value >= dropChance)) return null;

        var seed = seeds[Random.Range(0, seeds.Length)];
        if (seed != null && seed.category == ItemCategory.Seed) return seed;
        Debug.LogWarning($"{name}: danh sách hạt giống chứa một vật phẩm không hợp lệ.", this);
        return null;
    }
}
