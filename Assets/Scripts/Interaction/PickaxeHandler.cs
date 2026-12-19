using Tool = PlayerToolController.ToolType;
using Anim = PlayerAnimationController.Anim;

// Player-side tool selection and animation. Damage is committed only on impact.
public static class PickaxeHandler
{
    public static bool CanHit(IDestroyable target, Tool tool) => tool switch
    {
        Tool.Axe => target is TreeInteraction tree && tree != null && tree.CanTakeHit,
        Tool.Pickaxe => target is RockInteraction rock && rock != null && rock.CanTakeHit,
        Tool.Hammer => HammerHandler.CanHit(target),
        _ => false
    };

    public static bool Execute(IDestroyable target, Tool tool, int damage, PlayToolAction play)
    {
        if (damage <= 0 || !CanHit(target, tool)) return false;
        var action = tool == Tool.Axe ? Anim.Chop : Anim.Mine;
        return play(action, () =>
        {
            if (!CanHit(target, tool)) return false;
            target.ApplyHit(damage);
            return true;
        });
    }
}
