// Đọc các action trong map Player và chuyển chúng thành hướng di chuyển, lệnh tương tác hoặc lệnh xem thử
// animation.

using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerCommand { None, Next, Previous, Preview, Interact }

public sealed class PlayerActionInput
{
    readonly InputAction move, next, previous, attack, interact;

    public PlayerActionInput(InputActionMap map)
    {
        move = map.FindAction("Move", true);
        attack = map.FindAction("Attack", true);
        interact = map.FindAction("Interact", true);
        next = map.FindAction("Next", true);
        previous = map.FindAction("Previous", true);
    }

    public Vector2 Movement => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);

    public PlayerCommand ReadCommand(out bool targetInFront)
    {
        targetInFront = false;
        InputAction action;
        PlayerCommand command;
        if (next.WasPressedThisFrame()) { action = next; command = PlayerCommand.Next; }
        else if (previous.WasPressedThisFrame()) { action = previous; command = PlayerCommand.Previous; }
        else if (interact.WasPressedThisFrame()) { action = interact; command = PlayerCommand.Interact; }
        else if (attack.WasPressedThisFrame())
        {
            action = attack;
            command = action.activeControl?.device is Keyboard ? PlayerCommand.Preview : PlayerCommand.Interact;
        }
        else return PlayerCommand.None;

        var device = action.activeControl?.device;
        targetInFront = device is Gamepad || device is Joystick;
        return command;
    }
}
