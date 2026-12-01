// Lớp cơ sở cho object tương tác trên bản đồ. Mỗi loại object khai báo animation, điều kiện cho phép tương
// tác và tác động khi bị chạm.

using UnityEngine;

// A placed object supplies its own action and gameplay effect.
[RequireComponent(typeof(ObjectPlacementData))]
public abstract class CellInteraction : MonoBehaviour
{
    public abstract CharacterAnimDriver.Anim Animation { get; }
    public virtual bool Available => isActiveAndEnabled;
    public abstract void ApplyImpact();
}
