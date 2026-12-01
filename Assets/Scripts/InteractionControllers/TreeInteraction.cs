// Nối thao tác trên cây gỗ với animation Chop và chuyển cú chặt trúng sang TreeController để xử lý máu cây.

using UnityEngine;

[RequireComponent(typeof(TreeController))]
public class TreeInteraction : CellInteraction
{
    public override CharacterAnimDriver.Anim Animation => CharacterAnimDriver.Anim.Chop;
    public override void ApplyImpact() => GetComponent<TreeController>().Chop();
}
