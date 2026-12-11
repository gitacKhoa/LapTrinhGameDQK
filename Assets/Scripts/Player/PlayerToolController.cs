using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class PlayerToolController : MonoBehaviour
{
    // Preserve existing serialized enum values.
    public enum ToolType { None = 0, Hoe = 1, WateringCan = 2, Axe = 3 }

    [SerializeField] private ToolType currentTool = ToolType.Hoe;
    private InputAction nextAction;
    private InputAction previousAction;
    private bool enabledNext;
    private bool enabledPrevious;

    public ToolType CurrentTool => currentTool;

    private void OnEnable()
    {
        var player = GetComponent<PlayerController>();
        var map = player != null ? player.ActionMap : null;
        nextAction = map?.FindAction("Next");
        previousAction = map?.FindAction("Previous");
        if (nextAction != null)
        {
            nextAction.performed += OnNext;
            enabledNext = !nextAction.enabled;
            nextAction.Enable();
        }
        if (previousAction != null)
        {
            previousAction.performed += OnPrevious;
            enabledPrevious = !previousAction.enabled;
            previousAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (nextAction != null)
        {
            nextAction.performed -= OnNext;
            if (enabledNext) nextAction.Disable();
        }
        if (previousAction != null)
        {
            previousAction.performed -= OnPrevious;
            if (enabledPrevious) previousAction.Disable();
        }
    }

    public void SelectTool(ToolType tool)
    {
        if (tool < ToolType.None || tool > ToolType.Axe) return;
        currentTool = tool;
    }

    public void SelectNextTool() => SelectTool((ToolType)(((int)currentTool + 1) % 4));
    public void SelectPreviousTool() => SelectTool((ToolType)(((int)currentTool + 3) % 4));
    private void OnNext(InputAction.CallbackContext context) => SelectNextTool();
    private void OnPrevious(InputAction.CallbackContext context) => SelectPreviousTool();
}
