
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


    // ==========================================
    // 2. MOVEMENT SETTINGS
    // ==========================================

    [Header("Movement Settings")]

    [SerializeField, Min(0f)] private float moveSpeed = 4f;

    [SerializeField, Min(1f)]
    private float sprintMultiplier = 1.5f;


    // ==========================================
    // 3. REFERENCES
    // ==========================================

    [Header("References")]

    [SerializeField] private Rigidbody2D rb;

    [SerializeField]
    private PlayerAnimationController animationController;


    // ==========================================
    // 4. RUNTIME DATA
    // ==========================================

    private Vector2 moveInput;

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

    public InputActionMap ActionMap => moveAction != null ? moveAction.action?.actionMap : null;

    public Vector2 FacingDirection =>
        animationController != null
            ? animationController.FacingDirection
            : Vector2.down;

    public bool IsBusy =>
        animationController != null &&
        animationController.IsBusy;

    public bool IsMoving =>
        !IsBusy && moveInput.sqrMagnitude > 0.001f;

    public bool IsCarrying => isCarrying;


    // ==========================================
    // 7. INITIALIZATION
    // ==========================================

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();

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
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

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

        SubscribeAction(interactAction, OnInteract);
        SubscribeAction(attackAction, OnAttackAction);
    }

    private void OnDisable()
    {
        UnsubscribeAction(interactAction, OnInteract);
        UnsubscribeAction(attackAction, OnAttackAction);

        DisableAction(moveAction);
        DisableAction(sprintAction);
        DisableAction(interactAction);
        DisableAction(attackAction);

        moveInput = Vector2.zero;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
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

    private void SubscribeAction(
        InputActionReference reference,
        Action<InputAction.CallbackContext> callback)
    {
        if (reference != null && reference.action != null)
            reference.action.performed += callback;
    }

    private void UnsubscribeAction(
        InputActionReference reference,
        Action<InputAction.CallbackContext> callback)
    {
        if (reference != null && reference.action != null)
            reference.action.performed -= callback;
    }


    // ==========================================
    // 9. UPDATE
    // ==========================================

    private void Update()
    {
        ReadMovementInput();

        // Send movement information to animation controller.
        animationController?.SetMovement(moveInput, isCarrying);
    }


    // ==========================================
    // 10. INPUT READING
    // ==========================================

    private void ReadMovementInput()
    {
        if (moveAction == null || moveAction.action == null)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = moveAction.action.ReadValue<Vector2>();

        // Prevent faster diagonal movement.
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
    }


    // ==========================================
    // 11. PHYSICS MOVEMENT
    // ==========================================

    private void FixedUpdate()
    {
        // Stop movement while performing an action.
        if (IsBusy || moveInput.sqrMagnitude <= 0.001f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float currentSpeed = moveSpeed;

        bool isSprinting =
            sprintAction != null &&
            sprintAction.action != null &&
            sprintAction.action.IsPressed();

        if (isSprinting)
            currentSpeed *= sprintMultiplier;

        // Apply movement.
        rb.linearVelocity = moveInput * currentSpeed;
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

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (!context.performed || IsBusy)
            return;

        if (Mouse.current == null)
            return;

        Vector3 mousePosition = Mouse.current.position.ReadValue();

        RightClickRequested?.Invoke(mousePosition);

    }

    private void OnAttackAction(InputAction.CallbackContext context)
    {
        if (!context.performed || IsBusy)
            return;
        if (Mouse.current == null)
            return;

        Vector3 mousePosition = Mouse.current.position.ReadValue();
        AttackActionRequested?.Invoke(mousePosition);
    }

    public void SetFacingDirection(Vector2 direction)
    {
        animationController?.SetFacingDirection(direction);
    }
}
