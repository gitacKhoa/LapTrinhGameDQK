using UnityEngine;

[CreateAssetMenu(fileName = "BushData", menuName = "Scriptable Objects/BushData")]
public class BushData : ScriptableObject
{
    internal const int DefaultMaxHealth = 1;
    [SerializeField, Min(1)] private int maxHealth = DefaultMaxHealth;

    [Header("Hạt giống rơi khi phá bụi")]
    [SerializeField, Range(0f, 1f)] private float dropChance = 0.3f;
    [SerializeField, Min(1)] private int dropCount = 1;
    [SerializeField, Min(0f), Tooltip("Thời gian chờ trước khi nhặt được hạt (giây).")]
    private float pickupDelay = 0.2f;
    [SerializeField, Tooltip("Chọn ngẫu nhiên một hạt trong danh sách. Để trống nếu không rơi hạt.")]
    private ItemData[] seeds = System.Array.Empty<ItemData>();

    internal int MaxHealth => maxHealth;
    internal int DropCount => dropCount;
    internal float PickupDelay => pickupDelay;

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
