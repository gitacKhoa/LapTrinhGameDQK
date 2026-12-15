
using System.Collections;
using UnityEngine;

// The file name matches this MonoBehaviour so Unity can resolve the attached script.
[DisallowMultipleComponent]
public class PlayerAnimationController : MonoBehaviour
{
    // ==========================================
    // 1. ANIMATION STATES
    // ==========================================

    public enum Anim
    {
        Idle = 0,
        Walk = 1,
        Hoe = 2,
        Water = 3,
        Harvest = 4,
        Chop = 5,
        Mine = 6,
        CarryIdle = 7,
        CarryWalk = 8
    }

    public enum Dir
    {
        Down = 0,
        Up = 1,
        Left = 2,
        Right = 3
    }


    // ==========================================
    // 2. REFERENCES
    // ==========================================

    [Header("References")]

    [SerializeField] private Animator animator;


    // ==========================================
    // 3. ANIMATOR PARAMETERS
    // ==========================================

    [Header("Animator Parameters")]

    [SerializeField] private string animParameter = "Anim";
    [SerializeField] private string dirParameter = "Dir";

    private int animHash;
    private int dirHash;


    // ==========================================
    // 4. RUNTIME DATA
    // ==========================================

    private Dir facingDirection = Dir.Down;

    private Vector2 currentMoveInput;
    private bool isCarrying;

    private Coroutine actionCoroutine;
    private System.Action pendingImpact;


    // ==========================================
    // 5. PUBLIC PROPERTIES
    // ==========================================

    public bool IsBusy { get; private set; }

    public Dir Facing => facingDirection;

    public Vector2 FacingDirection => facingDirection switch
    {
        Dir.Down => Vector2.down,
        Dir.Up => Vector2.up,
        Dir.Left => Vector2.left,
        Dir.Right => Vector2.right,
        _ => Vector2.down
    };


    // ==========================================
    // 6. INITIALIZATION
    // ==========================================

    private void Reset()
    {
        animator = GetComponentInChildren<Animator>(true);
    }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        if (animator == null)
        {
            Debug.LogError(
                "PlayerAnimationController: Animator is missing!",
                this
            );

            enabled = false;
            return;
        }

        animHash = Animator.StringToHash(animParameter);
        dirHash = Animator.StringToHash(dirParameter);

        Apply(Anim.Idle);
    }

    private void OnDisable() => StopAction();

    private void StopAction()
    {
        pendingImpact = null;
        if (actionCoroutine != null)
        {
            StopCoroutine(actionCoroutine);
            actionCoroutine = null;
        }

        IsBusy = false;
    }


    // ==========================================
    // 7. MOVEMENT ANIMATION
    // ==========================================

    public void SetMovement(Vector2 move, bool carrying = false)
    {
        // Store latest movement information.
        // These values are also used when an action finishes.

        currentMoveInput = Vector2.ClampMagnitude(move, 1f);
        isCarrying = carrying;

        // Do not interrupt an action animation.
        if (IsBusy)
            return;

        SetFacingDirection(currentMoveInput);

        Apply(GetMovementAnimation());
    }

    private Anim GetMovementAnimation()
    {
        bool isMoving = currentMoveInput.sqrMagnitude > 0.001f;

        if (isCarrying)
        {
            return isMoving
                ? Anim.CarryWalk
                : Anim.CarryIdle;
        }

        return isMoving
            ? Anim.Walk
            : Anim.Idle;
    }


    //// ==========================================
    //// 8. FACING DIRECTION (LOẠI)
    //// ==========================================

    //private void UpdateFacingDirection(Vector2 move)
    //{
    //    if (move.sqrMagnitude <= 0.001f)
    //        return;

    //    // Choose the dominant movement axis.
    //    // When diagonal values are equal, prioritize vertical.

    //    if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
    //    {
    //        facingDirection = move.x < 0
    //            ? Dir.Left
    //            : Dir.Right;
    //    }
    //    else
    //    {
    //        facingDirection = move.y < 0
    //            ? Dir.Down
    //            : Dir.Up;
    //    }
    //}


    // ==========================================
    // 9. ACTION ANIMATION
    // ==========================================

    public bool TryPlayAction(Anim action, float duration, System.Action onImpact = null)
    {
        if (animator == null || IsBusy)
            return false;

        // Prevent using locomotion states as action animations.

        if (action == Anim.Idle ||
            action == Anim.Walk ||
            action == Anim.CarryIdle ||
            action == Anim.CarryWalk)
        {
            Debug.LogWarning(
                "TryPlayAction only accepts action animations.",
                this
            );

            return false;
        }

        if (duration < 0f)
        {
            Debug.LogWarning("Animation duration cannot be negative.", this);
            return false;
        }

        IsBusy = true;
        pendingImpact = onImpact;

        actionCoroutine = StartCoroutine(
            PlayActionRoutine(action, duration)
        );

        return true;
    }

    // Opening the bag cancels an uncommitted swing, including its end-of-clip fallback.
    public void CancelPendingImpact()
    {
        if (pendingImpact == null) return;
        StopAction();
        Apply(Anim.Idle);
    }

    // Player clips signal the contact frame. Blend trees may fire more than one event.
    private void OnActionImpact()
    {
        var impact = pendingImpact;
        pendingImpact = null;
        impact?.Invoke();
    }

    private IEnumerator PlayActionRoutine(Anim action, float duration)
    {
        Apply(action);

        yield return new WaitForSeconds(duration);

        // Some character sheets do not have an impact event.
        OnActionImpact();

        // Action completed.
        IsBusy = false;
        actionCoroutine = null;

        Apply(GetMovementAnimation());
    }


    // ==========================================
    // 10. APPLY ANIMATION
    // ==========================================

    private void Apply(Anim animation)
    {
        if (animator == null)
            return;

        animator.SetInteger(animHash, (int)animation);
        animator.SetFloat(dirHash, (float)facingDirection);
    }


    public void SetFacingDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.001f)
            return;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            facingDirection = direction.x < 0
                ? Dir.Left
                : Dir.Right;
        }
        else
        {
            facingDirection = direction.y < 0
                ? Dir.Down
                : Dir.Up;
        }

        ApplyCurrentAnimationDirection();
    }

    private void ApplyCurrentAnimationDirection()
    {
        if (animator == null)
            return;

        animator.SetFloat(dirHash, (float)facingDirection);
    }
}
