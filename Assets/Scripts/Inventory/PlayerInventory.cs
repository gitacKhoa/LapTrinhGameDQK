using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Read the bag toggle before PlayerController polls movement.
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class PlayerInventory : MonoBehaviour
{
    [Serializable]
    private struct StartingStack
    {
        public ItemData item;
        [Min(1)] public int count;
        public bool inBackpack;
    }

    [SerializeField] private StartingStack[] startingItems = Array.Empty<StartingStack>();
    private InventoryModel model;
    private InventoryView view;
    private PlayerController player;
    private int dragSource = -1;
    private int toggleFrame = -1;
    private float nextFullMessage;
    private readonly List<RaycastHit2D> dropHits = new(4);

    public InventoryModel Model => model ??= CreateModel();
    public int SelectedSlot { get; private set; }
    public ItemStack SelectedStack => Model[SelectedSlot];
    public bool IsOpen { get; private set; }
    public void Notify(string message) => view?.Notify(message);

    private InventoryModel CreateModel()
    {
        var bag = new InventoryModel();
        foreach (var entry in startingItems)
            if (bag.Add(entry.item, entry.count, entry.inBackpack) != 0)
                Debug.LogWarning("Invalid or overflowing starting stack.", this);
        return bag;
    }

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        view = new InventoryView(this, InventoryCatalog.Instance);
        Model.Changed += view.Refresh;
    }

    private void OnEnable()
    {
        view.Root.SetActive(true);
        view.Refresh();
    }

    private void OnDisable()
    {
        if (view == null || view.Root == null) return;
        if (IsOpen) SetOpen(false);
        view.Root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (view == null) return;
        Model.Changed -= view.Refresh;
        if (view.Root != null) Destroy(view.Root);
    }

    public bool BlocksPointer(Vector2 position) =>
        isActiveAndEnabled && (IsOpen || toggleFrame == Time.frameCount ||
            (view != null && view.ContainsHud(position)));

    public void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        dragSource = -1;
        // A split followed by a swap can leave 37 independent stacks in 36 slots.
        if (!open && !Model.ReturnCursor() && !Drop(-1, true)) return;
        IsOpen = open;
        toggleFrame = Time.frameCount;
        if (open) GetComponentInChildren<PlayerAnimationController>()?.CancelPendingImpact();
        view.SetOpen(open);
    }

    public void SelectSlot(int index)
    {
        if ((uint)index >= InventoryModel.HotbarSize || index == SelectedSlot) return;
        SelectedSlot = index;
        view?.Refresh();
        if (!IsOpen) view?.Notify(SelectedStack.Item?.displayName);
    }

    public void Cycle(int direction)
    {
        const int size = InventoryModel.HotbarSize;
        SelectSlot((SelectedSlot + direction % size + size) % size);
    }

    // WorldItem keeps the remainder. Don't fill a slot temporarily emptied by the cursor.
    public int Add(ItemData item, int count)
    {
        if (!Model.Cursor.IsEmpty || item == null || count <= 0) return Mathf.Max(0, count);
        int remaining = Model.Add(item, count);
        if (remaining < count) view?.Notify($"+{count - remaining}  {item.displayName}");
        else if (Time.unscaledTime >= nextFullMessage)
        {
            view?.Notify("Túi đồ đã đầy");
            nextFullMessage = Time.unscaledTime + 2f;
        }
        return remaining;
    }

    private void Update()
    {
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys != null)
        {
            if (keys.eKey.wasPressedThisFrame || (IsOpen && keys.escapeKey.wasPressedThisFrame))
            {
                SetOpen(!IsOpen);
                return;
            }
            for (int i = 0; i < InventoryModel.HotbarSize; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame)
                    SelectSlot(i);
        }

        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f) Cycle(wheel > 0 ? -1 : 1);
            view.UpdatePointer(mouse.position.ReadValue());
            HandleMouse(mouse, keys != null && keys.shiftKey.isPressed);
        }

        if (keys != null && keys.qKey.wasPressedThisFrame)
            Drop(IsOpen ? view.HoveredSlot : SelectedSlot, keys.ctrlKey.isPressed);
        view.UpdateNotice();
    }

    private void HandleMouse(Mouse mouse, bool shift)
    {
        int index = view.HoveredSlot;
        if (mouse.leftButton.wasPressedThisFrame)
        {
            dragSource = -1;
            if (view.OverToggle) SetOpen(!IsOpen);
            else if (!IsOpen) SelectSlot(index);
            else if (view.OverSort) Model.SortBackpack();
            else if (index >= 0)
            {
                if (shift && Model.Cursor.IsEmpty) Model.QuickMove(index);
                else
                {
                    if (Model.Cursor.IsEmpty && !Model[index].IsEmpty) dragSource = index;
                    Model.LeftClick(index);
                }
            }
        }
        if (!IsOpen) return;
        if (mouse.leftButton.wasReleasedThisFrame)
        {
            // A click leaves the stack on the cursor; a drag places it on release.
            if (dragSource >= 0 && index >= 0 && index != dragSource) Model.LeftClick(index);
            dragSource = -1;
        }
        if (index >= 0 && mouse.rightButton.wasPressedThisFrame) Model.RightClick(index);
    }

    private bool Drop(int index, bool wholeStack)
    {
        bool held = !Model.Cursor.IsEmpty;
        if (!held && index < 0) return false;
        var stack = held ? Model.Cursor : Model[index];
        if (stack.IsEmpty) return false;

        int amount = wholeStack ? stack.Count : 1;
        if (WorldItem.Spawn(stack.Item, amount, DropPosition(), gameObject.scene, 1f) == null) return false;
        if (held) Model.TakeCursor(amount);
        else Model.Take(index, amount);
        return true;
    }

    private Vector3 DropPosition()
    {
        // Don't throw a stack through a wall or inside a solid rock.
        Vector2 direction = player != null ? player.FacingDirection : Vector2.down;
        float distance = 1.6f;
        gameObject.scene.GetPhysicsScene2D().Raycast(transform.position, direction, distance,
            new ContactFilter2D { useTriggers = false }, dropHits);
        foreach (var hit in dropHits)
        {
            if (hit.collider.gameObject.scene != gameObject.scene || hit.transform.IsChildOf(transform)) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.2f));
        }
        dropHits.Clear();
        return transform.position + (Vector3)(direction * distance);
    }
}
