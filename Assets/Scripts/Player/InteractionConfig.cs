using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Interaction Config", fileName = "InteractionConfig")]
public sealed class InteractionConfig : ScriptableObject
{
    [Min(0.1f), Tooltip("Bán kính từ chân nhân vật đến con trỏ, tính bằng đơn vị thế giới.")]
    public float radius = 3f;

    [Min(0.01f), Tooltip("Thời gian dùng công cụ (giây), cũng là mốc dự phòng khi clip thiếu sự kiện.")]
    public float actionDuration = 0.5f;

    [Min(1)] public int axeDamage = 1;
    [Min(1)] public int pickaxeDamage = 1;
    [Min(1)] public int hammerDamage = 1;

    public int Damage(PlayerToolController.ToolType tool) => tool switch
    {
        PlayerToolController.ToolType.Axe => axeDamage,
        PlayerToolController.ToolType.Pickaxe => pickaxeDamage,
        PlayerToolController.ToolType.Hammer => hammerDamage,
        _ => 0
    };
}

// Đo chính điểm bấm, không làm tròn sang tâm ô hoặc dùng tọa độ màn hình.
public static class InteractionRange
{
    public static bool Contains(Vector2 player, Vector2 point, float radius) =>
        radius > 0f && !float.IsInfinity(radius) && (point - player).sqrMagnitude <= radius * radius;
}
