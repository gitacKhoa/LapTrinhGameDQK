
using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    // ==========================================
    // 1. INPUT ACTIONS
    // ==========================================

    [Header("Input Actions")]

    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference sprintAction;

    [Space(5)]

    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private InputActionReference attackAction;


    [Header("References")]

    [SerializeField]
    private PlayerAnimationController animationController;


    // ==========================================
    // 4. RUNTIME DATA
    // ==========================================

    private Vector2 moveInput;
    private PlayerInventory inventory;

    private bool isCarrying;


    // ==========================================
    // 5. EVENTS
    // ==========================================

    public event Action<Vector3> RightClickRequested;
    public event Action<Vector3> AttackActionRequested;


    // ==========================================
    // 6. PUBLIC PROPERTIES
    // ==========================================

    public Vector2 MoveInput => moveInput;
    public bool IsSprinting => sprintAction != null && sprintAction.action?.IsPressed() == true;

    public InputActionMap ActionMap => moveAction != null ? moveAction.action?.actionMap : null;

    public Vector2 FacingDirection =>
        animationController != null
            ? animationController.FacingDirection
            : Vector2.down;

    public bool IsBusy => (inventory != null && inventory.BlocksGameplay) ||
        (animationController != null && animationController.IsBusy);

    public bool IsMoving =>
        !IsBusy && moveInput.sqrMagnitude > 0.001f;

    public bool IsCarrying => isCarrying;


    // ==========================================
    // 7. INITIALIZATION
    // ==========================================

    private void Reset()
    {
        animationController =
            GetComponent<PlayerAnimationController>();

        if (animationController == null)
        {
            animationController =
                GetComponentInChildren<PlayerAnimationController>(true);
        }
    }

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();

        if (animationController == null)
        {
            animationController =
                GetComponentInChildren<PlayerAnimationController>(true);
        }

        if (moveAction == null || moveAction.action == null)
        {
            Debug.LogError(
                "PlayerController: Move Action is missing!",
                this
            );
        }

        if (animationController == null)
        {
            Debug.LogWarning(
                "PlayerController: PlayerAnimationController is missing!",
                this
            );
        }
    }


    // ==========================================
    // 8. INPUT LIFECYCLE
    // ==========================================

    private void OnEnable()
    {
        EnableAction(moveAction);
        EnableAction(sprintAction);
        EnableAction(interactAction);
        EnableAction(attackAction);
    }

    private void OnDisable()
    {
        DisableAction(moveAction);
        DisableAction(sprintAction);
        DisableAction(interactAction);
        DisableAction(attackAction);

        moveInput = Vector2.zero;
    }

    private void EnableAction(InputActionReference reference)
    {
        if (reference != null && reference.action != null)
            reference.action.Enable();
    }

    private void DisableAction(InputActionReference reference)
    {
        if (reference != null && reference.action != null)
            reference.action.Disable();
    }


    // ==========================================
    // 9. UPDATE
    // ==========================================

    private void Update()
    {
        ReadMovementInput();
        ReadWorldActions();

        // Send movement information to animation controller.
        animationController?.SetMovement(moveInput, isCarrying);
    }


    // ==========================================
    // 10. INPUT READING
    // ==========================================

    private void ReadMovementInput()
    {
        if ((inventory != null && inventory.BlocksGameplay) || moveAction == null || moveAction.action == null)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = moveAction.action.ReadValue<Vector2>();

        // Prevent faster diagonal movement.
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
    }


    // ==========================================
    // 12. CARRYING STATE
    // ==========================================

    public void SetCarrying(bool value)
    {
        isCarrying = value;
    }


    // ==========================================
    // 13. PLAYER ACTIONS
    // ==========================================

    // InputAction callbacks run before PlayerInventory.Update processes E and UI clicks.
    // Resolve world actions afterwards so the bag always gets the first use of this frame.
    private void ReadWorldActions()
    {
        if (IsBusy || Mouse.current == null) return;
        bool interact = interactAction != null && interactAction.action?.WasPerformedThisFrame() == true;
        bool attack = attackAction != null && attackAction.action?.WasPerformedThisFrame() == true;
        if (!interact && !attack) return;

        Vector3 mousePosition = Mouse.current.position.ReadValue();
        if (inventory != null && inventory.BlocksPointer(mousePosition)) return;
        if (interact) RightClickRequested?.Invoke(mousePosition);
        if (attack && !IsBusy) AttackActionRequested?.Invoke(mousePosition);
    }

    public void SetFacingDirection(Vector2 direction)
    {
        animationController?.SetFacingDirection(direction);
    }
}
