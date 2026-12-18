using Anim = PlayerAnimationController.Anim;
using Tool = PlayerToolController.ToolType;

public static class BushHandler
{
    public static bool Execute(BushController bush, PlayerToolController tools, PlayToolAction play)
    {
        if (bush == null || !bush.CanTakeHit || tools == null) return false;
        var tool = tools.CurrentTool;
        if (tool == Tool.None) return false;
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
            if (tools != null && tools.CurrentTool == tool && bush != null) bush.ApplyHit();
        });
    }
}
