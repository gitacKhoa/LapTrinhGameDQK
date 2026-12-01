// Điều phối di chuyển và tương tác của Player: nhận lệnh, kiểm tra ô trong tầm, dừng hoặc di chuyển
// Rigidbody2D và yêu cầu phát animation.

using UnityEngine;
using UnityEngine.InputSystem;
using Anim = CharacterAnimDriver.Anim;

[RequireComponent(typeof(CharacterAnimDriver), typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] GridManager grid;
    [SerializeField] PlayerAnimationSelection selection = new();

    CharacterAnimDriver visuals;
    Rigidbody2D body;
    PlayerActionInput input;
    PlayerInteraction interactions;
    Vector2 movement;
    Vector2? stoppedInput;
    bool carrying;
    bool previewCarryWalk;
    bool manualPlayback;

    void Awake()
    {
        visuals = GetComponent<CharacterAnimDriver>();
        body = GetComponent<Rigidbody2D>();
        input = new PlayerActionInput(InputSystem.actions.FindActionMap("Player", true));
    }

    void Start()
    {
        if (grid == null)
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                grid = root.GetComponentInChildren<GridManager>();
                if (grid != null) break;
            }
        if (grid != null) interactions = new PlayerInteraction(grid);
    }

    void Update()
    {
        Vector2 held = input.Movement;
        if (stoppedInput != held) stoppedInput = null;
        movement = stoppedInput.HasValue ? Vector2.zero : held;
        if (movement != Vector2.zero) previewCarryWalk = false;
        if (!previewCarryWalk) visuals.SetMovement(movement, carrying);

        var command = input.ReadCommand(out bool targetInFront);
        if (command == PlayerCommand.None) return;
        if (!TryGetReachableCell(targetInFront, out var cell))
        {
            StopAtCurrentCell(held);
            return;
        }

        if (command == PlayerCommand.Interact) Interact(cell, held);
        else Preview(command);
        if (visuals.Busy) body.linearVelocity = Vector2.zero;
    }

    bool TryGetReachableCell(bool targetInFront, out Vector3Int cell)
    {
        cell = default;
        if (grid == null) return false;
        var origin = grid.WorldToCell(body.position);
        if (targetInFront) cell = origin + Vector3Int.RoundToInt(visuals.FacingVector);
        else if (!TargetSelector.TryGetPointerCell(grid, Camera.main, out cell)) return false;
        return PlayerInteraction.InReach(origin, cell);
    }

    void Interact(Vector3Int cell, Vector2 held)
    {
        if (visuals.Busy && !manualPlayback) return;
        if (!interactions.TryResolve(cell, out var interaction))
        {
            StopAtCurrentCell(held);
            return;
        }
        visuals.CancelAction();
        manualPlayback = false;
        previewCarryWalk = false;
        visuals.Face(grid.CellToWorld(cell) - transform.position);
        visuals.Play(interaction.Animation, () =>
        {
            if (PlayerInteraction.InReach(grid.WorldToCell(body.position), cell))
                interaction.ApplyImpact();
        });
    }

    void Preview(PlayerCommand command)
    {
        if (visuals.Busy && !manualPlayback) return;
        visuals.CancelAction();
        manualPlayback = true;
        if (command == PlayerCommand.Next) selection.Cycle(1);
        if (command == PlayerCommand.Previous) selection.Cycle(-1);
        var action = selection.Current;
        carrying = action == Anim.CarryIdle || action == Anim.CarryWalk;
        previewCarryWalk = action == Anim.CarryWalk && movement == Vector2.zero;
        if (previewCarryWalk) visuals.ShowCarryWalk();
        else if (carrying) visuals.SetMovement(movement, true);
        else visuals.Play(action);
    }

    void StopAtCurrentCell(Vector2 held)
    {
        visuals.CancelAction();
        stoppedInput = held;
        movement = Vector2.zero;
        previewCarryWalk = false;
        body.linearVelocity = Vector2.zero;
        visuals.SetMovement(Vector2.zero, carrying);
    }

    void FixedUpdate() => body.linearVelocity = visuals.Busy ? Vector2.zero : movement * moveSpeed;

    void OnDisable()
    {
        if (visuals != null) visuals.CancelAction();
        if (body != null) body.linearVelocity = Vector2.zero;
        movement = Vector2.zero;
        stoppedInput = null;
        previewCarryWalk = false;
    }
}
