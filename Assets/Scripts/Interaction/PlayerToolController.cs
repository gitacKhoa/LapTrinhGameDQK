using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInventory))]
public class PlayerToolController : MonoBehaviour
{
    // Preserve existing serialized enum values.
    public enum ToolType { None = 0, Hoe = 1, WateringCan = 2, Axe = 3, Pickaxe = 4, Hammer = 5 }

    [SerializeField] private string nextActionName = "Next";
    [SerializeField] private string previousActionName = "Previous";

    private PlayerInventory inventory;
    private PlayerInventory Inventory => inventory != null ? inventory : inventory = GetComponent<PlayerInventory>();
    private InputAction nextAction;
    private InputAction previousAction;
    private bool enabledNext;
    private bool enabledPrevious;

    // The selected slot is the sole source of truth, even after moving or dropping a tool.
    public ToolType CurrentTool => ToolFor(Inventory.SelectedStack);

    internal const int MaxUpgradeMask = 7;
    private int upgradeMask;
    internal event System.Action UpgradesChanged;
    internal int UpgradeMask
    {
        get => upgradeMask;
        set
        {
            if (upgradeMask == value) return;
            upgradeMask = value;
            UpgradesChanged?.Invoke();
        }
    }

    internal static int UpgradeBit(ToolType tool) => tool switch
    {
        ToolType.WateringCan => 1,
        ToolType.Axe => 2,
        ToolType.Pickaxe => 4,
        _ => 0
    };

    internal bool IsUpgraded(ToolType tool) => (UpgradeMask & UpgradeBit(tool)) != 0;

    internal int DamageMultiplier(ToolType tool) =>
        (tool == ToolType.Axe || tool == ToolType.Pickaxe) && IsUpgraded(tool) ? 2 : 1;

    private static ToolType ToolFor(ItemStack stack) => InventoryCatalog.Instance.GetTool(stack.Item);

    private void OnEnable()
    {
        var player = GetComponent<PlayerController>();
        var map = player != null ? player.ActionMap : null;
        nextAction = map?.FindAction(nextActionName);
        previousAction = map?.FindAction(previousActionName);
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
        for (int i = 0; i < Inventory.Model.HotbarCount; i++)
        {
            if (ToolFor(Inventory.Model[i]) != tool) continue;
            Inventory.SelectSlot(i);
            return;
        }
    }

    public void SelectNextTool() => Inventory.Cycle(1);
    public void SelectPreviousTool() => Inventory.Cycle(-1);
    private void OnNext(InputAction.CallbackContext context)
    {
        if (!Inventory.BlocksGameplay) SelectNextTool();
    }

    private void OnPrevious(InputAction.CallbackContext context)
    {
        if (!Inventory.BlocksGameplay) SelectPreviousTool();
    }
}
