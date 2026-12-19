using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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

    [SerializeField] private UIDocument document;
    [SerializeField] private PlayerMenus menus;

    [Header("Sức chứa khi bắt đầu")]
    [SerializeField, Range(1, InventoryModel.HotbarSize)]
    private int hotbarSlotCount = InventoryModel.HotbarSize;
    [SerializeField, Range(0, InventoryModel.BackpackSize)]
    private int backpackSlotCount = InventoryModel.BackpackSize;
    [SerializeField] private StartingStack[] startingItems = Array.Empty<StartingStack>();

    private enum Modifier { Shift, Ctrl, Alt }

    [Header("Phím tắt túi đồ")]
    [SerializeField] private Key toggleKey = Key.E;
    [SerializeField] private Key closeKey = Key.Escape;
    [SerializeField] private Key foodKey = Key.F;
    [SerializeField] private Key dropKey = Key.Q;
    [SerializeField] private Modifier quickMoveModifier = Modifier.Shift;
    [SerializeField] private Modifier dropStackModifier = Modifier.Ctrl;
    [SerializeField, Tooltip("Một phím cho mỗi ô thanh nhanh. Chọn None để bỏ phím tắt.")]
    private Key[] hotbarKeys =
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };
    [SerializeField] private bool useNumpad = true;
    [SerializeField] private bool useScrollWheel = true;
    [SerializeField] private bool invertScroll;

    [Header("Thả vật phẩm")]
    [SerializeField, Min(1)] private int dropAmount = 1;
    [SerializeField, Min(0f)] private float dropDistance = 1.6f;
    [SerializeField, Min(0f)] private float obstacleClearance = 0.2f;
    [SerializeField, Min(0f)] private float dropPickupDelay = 1f;

    [Header("Thông báo (giây)")]
    [SerializeField, Min(0f)] private float noticeDuration = 1.6f;
    [SerializeField, Min(0f)] private float fullBagNoticeInterval = 2f;

    private InventoryModel model;
    private InventoryView view;
    private LanternLight carriedLight;
    private PlayerController player;
    private PlayerData vitals;
    private int dragSource = -1;
    private int blockPointerFrame = -1;
    private float nextFullMessage;
    private readonly List<RaycastHit2D> dropHits = new(4);

    public InventoryModel Model => model ??= CreateModel();
    public int SelectedSlot { get; private set; }
    public ItemStack SelectedStack => Model[SelectedSlot];
    public bool IsOpen { get; private set; }
    internal StorageChest Chest { get; private set; }
    public event Action VisibilityChanged;
    internal event Action FoodConsumed;
    internal event Action<Vector3> ItemCollected;
    private bool MenuOpen => menus != null && menus.BlocksGameplay;
    private bool InputBlocked => (vitals != null && vitals.IsExhausted) || MenuOpen;
    internal bool BlocksNavigation => IsOpen || MenuOpen;
    public bool BlocksGameplay => IsOpen || InputBlocked;
    public void Notify(string message) => view?.Notify(message);
    internal float NoticeDuration => noticeDuration;
    internal string FoodKeyLabel => KeyLabel(foodKey);
    internal string ToggleKeyLabel => KeyLabel(toggleKey);
    internal string CloseKeyLabel => KeyLabel(closeKey);
    internal string DropKeyLabel => KeyLabel(dropKey);
    internal string QuickMoveLabel => quickMoveModifier.ToString();
    internal string DropStackLabel => dropStackModifier.ToString();
    internal string HotbarLabel(int index) => index < hotbarKeys.Length ? KeyLabel(hotbarKeys[index]) : "";

    private static string KeyLabel(Key key) => key switch
    {
        Key.None => "—",
        Key.Escape => "Esc",
        >= Key.Digit1 and <= Key.Digit9 => (key - Key.Digit1 + 1).ToString(),
        Key.Digit0 => "0",
        _ => key.ToString()
    };

    private InventoryModel CreateModel()
    {
        var bag = new InventoryModel(hotbarSlotCount, backpackSlotCount);
        int initialCapacity = bag.UsableCapacity;
        foreach (var entry in startingItems)
            if (entry.item == null || entry.count <= 0 ||
                bag.AddStartingStack(entry.item, entry.count, entry.inBackpack) != 0)
                Debug.LogWarning($"Đồ khởi đầu không hợp lệ hoặc vượt sức chứa tối đa: {entry.item}.", this);
        if (bag.UsableCapacity > initialCapacity)
            Debug.LogWarning($"Đã mở thêm {bag.UsableCapacity - initialCapacity} ô để chứa đủ đồ khởi đầu.", this);
        return bag;
    }

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        vitals = GetComponent<PlayerData>();
    }

    internal PlayerToolController Tools { get; private set; }

    private void OnEnable()
    {
        Tools = GetComponent<PlayerToolController>();
        if (Tools != null) Tools.UpgradesChanged += RefreshView;
        Model.Changed += RefreshView;
        BindDocument();
        RefreshLight();
    }

    // UIDocument can reload its visual tree when the player prefab is re-enabled.
    private void BindDocument()
    {
        if (document == null || document.rootVisualElement?.panel == null) return;
        var root = document.rootVisualElement.Q("inventory-root");
        if (root != null) view = new InventoryView(this, root);
    }

    private void RefreshView()
    {
        RefreshLight();
        view?.Refresh();
    }

    private void RefreshLight()
    {
        bool lit = isActiveAndEnabled && SelectedStack.Item?.IsLightSource == true;
        if (lit && carriedLight == null)
            carriedLight = InventoryCatalog.Instance.LanternPrefab.CreateCarriedLight(transform);
        if (carriedLight != null) carriedLight.gameObject.SetActive(lit);
    }

    private void OnDisable()
    {
        if (IsOpen) SetOpen(false);
        if (Tools != null) Tools.UpgradesChanged -= RefreshView;
        Model.Changed -= RefreshView;
        if (carriedLight != null) carriedLight.gameObject.SetActive(false);
        view?.Hide();
        view = null;
    }

    public bool BlocksPointer(Vector2 position) =>
        isActiveAndEnabled && (BlocksNavigation || blockPointerFrame == Time.frameCount ||
            (menus != null && menus.BlocksPointer(position)) ||
            (view != null && view.ContainsHud(position)));

    internal void OpenChest(StorageChest chest)
    {
        if (chest == null || IsOpen || InputBlocked || !Model.Cursor.IsEmpty || view?.IsAttached != true) return;
        Chest = chest;
        Chest.SetOpen(true);
        SetOpen(true);
    }

    public void SetOpen(bool open)
    {
        if (open == IsOpen || (open && InputBlocked)) return;
        dragSource = -1;
        // A split followed by a swap can leave 37 independent stacks in 36 slots.
        if (!open && !Model.ReturnCursor() && !Drop(-1, true)) return;
        if (!open && Chest != null)
        {
            Chest.SetOpen(false);
            Chest = null;
        }
        IsOpen = open;
        blockPointerFrame = Time.frameCount;
        if (open) GetComponentInChildren<PlayerAnimationController>()?.CancelPendingImpact();
        view?.SetOpen(open);
        VisibilityChanged?.Invoke();
    }

    public void SelectSlot(int index)
    {
        if ((uint)index >= Model.HotbarCount || index == SelectedSlot ||
            (vitals != null && vitals.IsExhausted)) return;
        SelectedSlot = index;
        RefreshView();
        if (!IsOpen) view?.NotifySelection();
    }

    internal void RestoreSlots(ItemStack[] slots, int selected)
    {
        dragSource = -1;
        SelectedSlot = selected;
        Model.RestoreSlots(slots, selected);
    }

    public void Cycle(int direction)
    {
        int size = Model.HotbarCount;
        SelectSlot((SelectedSlot + direction % size + size) % size);
    }

    // WorldItem keeps the remainder. Don't fill a slot temporarily emptied by the cursor.
    public int Add(ItemData item, int count)
    {
        if ((vitals != null && vitals.IsExhausted) || !Model.Cursor.IsEmpty || item == null || count <= 0)
            return Mathf.Max(0, count);
        int remaining = Model.Add(item, count);
        if (remaining < count) view?.Notify($"+{count - remaining}  {item.displayName}");
        else if (Time.unscaledTime >= nextFullMessage)
        {
            view?.Notify("Túi đồ đã đầy");
            nextFullMessage = Time.unscaledTime + fullBagNoticeInterval;
        }
        return remaining;
    }

    internal int CollectFrom(ItemData item, int amount, Vector3 origin)
    {
        if (menus != null && menus.InCutscene) return amount;
        int overflow = Add(item, amount);
        if (overflow < amount) ItemCollected?.Invoke(origin);
        return overflow;
    }

    // Sản phẩm đã thu không thể trả lại nguồn. Khác mua bán, chỉ thả phần không xếp vừa.
    internal int AddOrDrop(ItemData item, int amount, Vector3 origin)
    {
        int overflow = CollectFrom(item, amount, origin);
        if (overflow > 0)
            WorldItem.Spawn(item, overflow, DropPosition(), gameObject.scene, dropPickupDelay);
        return overflow;
    }

    private void Update()
    {
        if (view == null || !view.IsAttached)
        {
            BindDocument();
            if (view == null || !view.IsAttached) return;
        }
        if (InputBlocked) return;
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys != null)
        {
            if (Pressed(keys, toggleKey) || (IsOpen && Pressed(keys, closeKey)))
            {
                SetOpen(!IsOpen);
                return;
            }
            for (int i = 0; i < Model.HotbarCount && i < hotbarKeys.Length; i++)
            {
                Key key = hotbarKeys[i];
                if (Pressed(keys, key) || (useNumpad && key >= Key.Digit1 && key <= Key.Digit0 &&
                    Pressed(keys, key == Key.Digit0 ? Key.Numpad0 : Key.Numpad1 + (key - Key.Digit1))))
                    SelectSlot(i);
            }
        }

        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (useScrollWheel && wheel != 0f) Cycle((wheel > 0f) != invertScroll ? -1 : 1);
            view.UpdatePointer(mouse.position.ReadValue());
        }

        if (Chest != null)
        {
            if (mouse != null) HandleChest(mouse);
            view.UpdateNotice();
            return;
        }

        if (Pressed(keys, foodKey))
        {
            blockPointerFrame = Time.frameCount;
            dragSource = -1;
            ConsumeFood(view.FocusedSlot);
            return;
        }

        if (mouse != null) HandleMouse(mouse, Held(keys, quickMoveModifier));
        if (Pressed(keys, dropKey))
            Drop(IsOpen ? view.HoveredSlot : SelectedSlot, Held(keys, dropStackModifier));
        view.UpdateNotice();
    }

    private static bool Pressed(Keyboard keys, Key key) =>
        keys != null && key != Key.None && keys[key].wasPressedThisFrame;

    private static bool Held(Keyboard keys, Modifier modifier) => keys != null && modifier switch
    {
        Modifier.Shift => keys.shiftKey.isPressed,
        Modifier.Ctrl => keys.ctrlKey.isPressed,
        Modifier.Alt => keys.altKey.isPressed,
        _ => false
    };

    private void ConsumeFood(int index)
    {
        if (vitals == null || vitals.IsExhausted || (!IsOpen && player != null && player.IsBusy)) return;
        bool held = !Model.Cursor.IsEmpty;
        var item = (held ? Model.Cursor : Model[index]).Item;
        if (item == null || !item.edible || item.energyRestore <= 0)
        {
            view?.NotifyAction("Hãy chọn thức ăn hoặc đồ uống.");
            return;
        }

        float before = vitals.CurrentStamina;
        if (before >= vitals.MaxStamina)
        {
            view?.NotifyAction("Thể lực đã đầy.");
            return;
        }

        if (held) Model.TakeCursor(1);
        else Model.Take(index, 1);
        vitals.RestoreStamina(item.energyRestore);
        FoodConsumed?.Invoke();
        view?.NotifyAction($"{item.displayName}: +{vitals.CurrentStamina - before:0.##} thể lực  ({vitals.CurrentStamina:0.##}/{vitals.MaxStamina:0.##})");
    }

    private void HandleChest(Mouse mouse)
    {
        bool left = mouse.leftButton.wasPressedThisFrame;
        if (!left && !mouse.rightButton.wasPressedThisFrame) return;
        if (left && view.OverToggle) { SetOpen(false); return; }
        if (left && view.OverSort) { Model.SortBackpack(); return; }

        bool withdraw = view.HoveredChestSlot >= 0;
        int index = withdraw ? view.HoveredChestSlot : view.HoveredSlot;
        var source = withdraw ? Chest.Contents : Model;
        if (index < 0 || source[index].IsEmpty) return;
        int amount = left ? source[index].Count : 1;
        if (source.TransferTo(index, withdraw ? Model : Chest.Contents, amount) < amount)
            view.NotifyAction(withdraw ? "Túi đồ đã đầy." : "Rương đã đầy.");
    }

    private void HandleMouse(Mouse mouse, bool quickMove)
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
                if (quickMove && Model.Cursor.IsEmpty) Model.QuickMove(index);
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

        int amount = wholeStack ? stack.Count : Mathf.Min(dropAmount, stack.Count);
        if (WorldItem.Spawn(stack.Item, amount, DropPosition(), gameObject.scene, dropPickupDelay) == null) return false;
        if (held) Model.TakeCursor(amount);
        else Model.Take(index, amount);
        return true;
    }

    private Vector3 DropPosition()
    {
        // Don't throw a stack through a wall or inside a solid rock.
        Vector2 direction = player != null ? player.FacingDirection : Vector2.down;
        float distance = dropDistance;
        gameObject.scene.GetPhysicsScene2D().Raycast(transform.position, direction, distance,
            new ContactFilter2D { useTriggers = false }, dropHits);
        foreach (var hit in dropHits)
        {
            if (hit.collider.gameObject.scene != gameObject.scene || hit.transform.IsChildOf(transform)) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - obstacleClearance));
        }
        dropHits.Clear();
        return transform.position + (Vector3)(direction * distance);
    }
}
