using Tool = PlayerToolController.ToolType;
using Anim = PlayerAnimationController.Anim;

// Player-side tool selection and animation. Damage is committed only on impact.
public sealed class PickaxeHandler
{
    private readonly PlayerAnimationController animation;

    public PickaxeHandler(PlayerAnimationController animation) => this.animation = animation;

    public static bool CanHit(IDestroyable target, Tool tool) => tool switch
    {
        Tool.Axe => target is TreeInteraction tree && tree != null && tree.CanTakeHit,
        Tool.Pickaxe => target is RockInteraction rock && rock != null && rock.CanTakeHit,
        Tool.Hammer => HammerHandler.CanHit(target),
        _ => false
    };

    public bool Execute(IDestroyable target, Tool tool)
    {
        if (animation == null || !animation.isActiveAndEnabled || !CanHit(target, tool)) return false;
        var action = tool == Tool.Axe ? Anim.Chop : Anim.Mine;
        return animation.TryPlayAction(action, 0.5f, target.ApplyHit);
    }
}
