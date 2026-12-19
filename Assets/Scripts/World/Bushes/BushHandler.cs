using Anim = PlayerAnimationController.Anim;
using Tool = PlayerToolController.ToolType;

public static class BushHandler
{
    public static bool Execute(BushController bush, PlayerToolController tools, InteractionConfig config, PlayToolAction play)
    {
        if (bush == null || !bush.CanTakeHit || tools == null) return false;
        var tool = tools.CurrentTool;
        if (config == null) return false;
        int damage = config.BushDamage(tool) * tools.DamageMultiplier(tool);
        if (damage <= 0) return false;
        var motion = tool switch
        {
            Tool.Hoe => Anim.Hoe,
            Tool.WateringCan => Anim.Water,
            Tool.Axe => Anim.Chop,
            _ => Anim.Mine
        };

        return play(motion, () =>
        {
            // Đổi ô hoặc thả công cụ trước khung hình tác động sẽ hủy lần phá bụi này.
            if (tools == null || tools.CurrentTool != tool || bush == null || !bush.CanTakeHit) return false;
            bush.ApplyHit(damage);
            return true;
        });
    }
}
