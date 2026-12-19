using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Interaction Config", fileName = "InteractionConfig")]
public sealed class InteractionConfig : ScriptableObject
{
    [Min(0.1f), Tooltip("Bán kính từ chân nhân vật đến con trỏ, tính bằng đơn vị thế giới.")]
    public float radius = 3f;

    [Min(0.01f), Tooltip("Thời gian dùng công cụ (giây), cũng là mốc dự phòng khi clip thiếu sự kiện.")]
    public float actionDuration = 0.5f;

    [Header("Sát thương mỗi lần chạm mục tiêu")]
    [Min(1)] public int axeDamage = 1;
    [Min(1)] public int pickaxeDamage = 1;
    [Min(1)] public int hammerDamage = 1;
    [SerializeField, Min(1)] private int hoeBushDamage = 1;
    [SerializeField, Min(1)] private int wateringCanBushDamage = 1;

    [Header("Thể lực mỗi lần lao động thành công")]
    [SerializeField, Min(1)] private int cropStaminaCost = 1;
    [SerializeField, Min(1)] private int hoeWaterStaminaCost = 2;
    [SerializeField, Min(1)] private int chopMineStaminaCost = 3;

    internal int StaminaCost(PlayerAnimationController.Anim motion) => motion switch
    {
        PlayerAnimationController.Anim.Harvest => cropStaminaCost,
        PlayerAnimationController.Anim.Hoe or PlayerAnimationController.Anim.Water => hoeWaterStaminaCost,
        PlayerAnimationController.Anim.Chop or PlayerAnimationController.Anim.Mine => chopMineStaminaCost,
        _ => 0
    };

    public int Damage(PlayerToolController.ToolType tool) => tool switch
    {
        PlayerToolController.ToolType.Axe => axeDamage,
        PlayerToolController.ToolType.Pickaxe => pickaxeDamage,
        PlayerToolController.ToolType.Hammer => hammerDamage,
        _ => 0
    };

    internal int BushDamage(PlayerToolController.ToolType tool) => tool switch
    {
        PlayerToolController.ToolType.Hoe => hoeBushDamage,
        PlayerToolController.ToolType.WateringCan => wateringCanBushDamage,
        _ => Damage(tool)
    };
}

// Đo chính điểm bấm, không làm tròn sang tâm ô hoặc dùng tọa độ màn hình.
public static class InteractionRange
{
    public static bool Contains(Vector2 player, Vector2 point, float radius) =>
        radius > 0f && !float.IsInfinity(radius) && (point - player).sqrMagnitude <= radius * radius;
}
