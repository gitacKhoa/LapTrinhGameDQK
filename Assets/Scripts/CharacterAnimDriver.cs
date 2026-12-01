// Điều khiển trạng thái Anim và hướng Dir của nhân vật trong Animator. Khi Animation Event báo chạm mục
// tiêu, gọi tác động đã đăng ký đúng một lần.

using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class CharacterAnimDriver : MonoBehaviour
{
    public enum Anim { Idle, Walk, Hoe, Water, Harvest, Chop, Mine, CarryIdle, CarryWalk }
    public enum Dir { Down, Up, Left, Right }

    Animator animator;
    Dir facing = Dir.Down;
    Anim activeAction;
    Action pendingImpact;
    public bool Busy { get; private set; }

    void Awake() => animator = GetComponent<Animator>();
    void OnDisable() => CancelAction();

    public Vector2 FacingVector => facing switch
    {
        Dir.Down => Vector2.down, Dir.Up => Vector2.up,
        Dir.Left => Vector2.left, _ => Vector2.right
    };

    public void Face(Vector2 direction)
    {
        if (direction == Vector2.zero) return;
        facing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? (direction.x < 0f ? Dir.Left : Dir.Right)
            : (direction.y < 0f ? Dir.Down : Dir.Up);
    }

    public void SetMovement(Vector2 move, bool carrying = false)
    {
        if (Busy) return;
        Face(move);
        bool walking = move != Vector2.zero;
        Apply(carrying ? (walking ? Anim.CarryWalk : Anim.CarryIdle)
                       : (walking ? Anim.Walk : Anim.Idle));
    }

    public void ShowCarryWalk() => Apply(Anim.CarryWalk);

    public void Play(Anim action, Action impact = null)
    {
        if (Busy) return;
        pendingImpact = impact;
        StartCoroutine(PlayAction(action));
    }

    public IEnumerator PlayAction(Anim action, float duration = -1f)
    {
        if (Busy) yield break;
        Busy = true;
        activeAction = action;
        Apply(action);
        int hash = Animator.StringToHash("Base Layer." + action);
        animator.Play(hash, 0, 0f);
        if (duration >= 0f)
            yield return new WaitForSeconds(duration);
        else
        {
            AnimatorStateInfo state;
            do
            {
                yield return null;
                state = animator.GetCurrentAnimatorStateInfo(0);
            } while (state.fullPathHash != hash || state.normalizedTime < 1f);
        }
        pendingImpact = null;
        Busy = false;
        Apply(Anim.Idle);
    }

    // Animation Event on the contact frame of each directional action clip.
    public void OnActionImpact(int animation)
    {
        if (!Busy || animation != (int)activeAction) return;
        var impact = pendingImpact;
        pendingImpact = null;
        impact?.Invoke();
    }

    public void CancelAction()
    {
        StopAllCoroutines();
        pendingImpact = null;
        Busy = false;
    }

    void Apply(Anim action)
    {
        animator.SetInteger("Anim", (int)action);
        animator.SetFloat("Dir", (float)facing);
    }
}
