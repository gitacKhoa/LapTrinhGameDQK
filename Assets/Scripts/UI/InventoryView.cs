using UnityEngine;
using UnityEngine.UIElements;

// All controls, including the bag and chest slots, are authored in Inventory.uxml.
// This binding only caches references and projects the current model onto them.
internal sealed class InventoryView
{
    private readonly PlayerInventory owner;
    private readonly VisualElement root, hud, grid, hotbar, bag, close, sort, detailIcon, coin;
    private readonly Label usage, title, description, price, capacity, notice, help;
    private readonly string emptyTitle, emptyDescription, helpTemplate, defaultHelp;
    private string selectedCaption;
    private readonly SlotBinding[] slots = new SlotBinding[InventoryModel.Capacity];
    private readonly SlotBinding[] chestSlots = new SlotBinding[StorageChest.Capacity];
    private readonly VisualElement chestGrid;
    private readonly Label chestUsage;
    private readonly string chestHelp;
    private string CurrentHelp => owner.Chest != null ? chestHelp : defaultHelp;
    private readonly SlotBinding cursor;
    private float noticeUntil;

    public bool IsAttached => root.panel != null;
    public int HoveredSlot { get; private set; } = -1;
    public int HoveredChestSlot { get; private set; } = -1;
    public int FocusedSlot => owner.IsOpen && HoveredSlot >= 0 ? HoveredSlot : owner.SelectedSlot;
    public bool OverToggle { get; private set; }
    public bool OverSort { get; private set; }

    public InventoryView(PlayerInventory owner, VisualElement inventory)
    {
        this.owner = owner;
        root = inventory.Q("inv-main");
        hud = root.Q("inv-hud");
        grid = root.Q("inv-grid");
        chestGrid = root.Q("chest-grid");
        chestUsage = root.Q<Label>("chest-usage");
        chestHelp = $"Nhấp trái để chuyển cả chồng đồ     Nhấp phải để chuyển 1     {owner.CloseKeyLabel} để đóng";
        root.Q("chest-icon").style.backgroundImage = new StyleBackground(InventoryCatalog.Instance.OpenChest);
        for (int i = 0; i < chestSlots.Length; i++)
            chestSlots[i] = new SlotBinding(chestGrid.Q($"chest-slot-{i}"));
        hotbar = root.Q("inv-hotbar");
        bag = root.Q("inv-open");
        close = root.Q("inv-close");
        sort = root.Q("inv-sort");
        usage = root.Q<Label>("inv-usage");
        notice = root.Q<Label>("inv-notice");
        help = root.Q<Label>("inv-help");
        var bagKey = bag.Q<Label>("inv-open-key");
        bagKey.text = owner.ToggleKeyLabel;
        bag.tooltip = $"{root.Q<Label>("inv-title").text}  [{owner.ToggleKeyLabel}]";
        helpTemplate = help.text;
        defaultHelp = helpTemplate.Replace("{move}", owner.QuickMoveLabel)
            .Replace("{eat}", owner.FoodKeyLabel).Replace("{drop}", owner.DropKeyLabel)
            .Replace("{stack}", owner.DropStackLabel).Replace("{close}", owner.CloseKeyLabel);
        detailIcon = root.Q("inv-detail-icon");
        title = root.Q<Label>("inv-item-name");
        description = root.Q<Label>("inv-description");
        emptyTitle = title.text;
        emptyDescription = description.text;
        capacity = root.Q<Label>("inv-capacity");
        coin = root.Q("inv-coin");
        price = root.Q<Label>("inv-price");

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = root.Q($"inv-slot-{i}");
            slots[i] = new SlotBinding(slot);
            if (i < InventoryModel.HotbarSize) slot.Q<Label>("slot-number").text = owner.HotbarLabel(i);
        }
        cursor = new SlotBinding(root.Q("inv-cursor"));
        root.style.display = DisplayStyle.Flex;
        SetOpen(owner.IsOpen);
    }

    public void Hide()
    {
        // The same document may be rebound after disabling only the inventory component.
        title.text = emptyTitle;
        description.text = emptyDescription;
        help.text = helpTemplate;
        root.style.display = DisplayStyle.None;
    }

    public void SetOpen(bool open)
    {
        HoveredSlot = HoveredChestSlot = -1;
        OverToggle = OverSort = false;
        root.EnableInClassList("inv-open", open);
        root.EnableInClassList("inv-chest-mode", owner.Chest != null);
        bag.RemoveFromClassList("inv-hover");
        close.RemoveFromClassList("inv-hover");
        sort.RemoveFromClassList("inv-hover");
        help.text = CurrentHelp;
        Notify(null);
        Refresh();
    }

    public void Refresh()
    {
        int used = 0;
        if (!owner.Model.IsUsable(HoveredSlot)) HoveredSlot = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            bool usable = owner.Model.IsUsable(i);
            slots[i].Root.style.display = usable ? DisplayStyle.Flex : DisplayStyle.None;
            if (!usable) continue;
            var stack = owner.Model[i];
            if (!stack.IsEmpty) used++;
            slots[i].Draw(stack, IsUpgraded(stack));
            slots[i].Root.EnableInClassList("inv-selected", i == owner.SelectedSlot);
            slots[i].Root.EnableInClassList("inv-hover", i == HoveredSlot);
        }
        usage.text = $"{used} / {owner.Model.UsableCapacity} ô";
        if (owner.Chest != null)
        {
            int stored = 0;
            for (int i = 0; i < chestSlots.Length; i++)
            {
                var stack = owner.Chest.Contents[i];
                if (!stack.IsEmpty) stored++;
                chestSlots[i].Draw(stack, false);
                chestSlots[i].Root.EnableInClassList("inv-hover", i == HoveredChestSlot);
            }
            chestUsage.text = $"{stored} / {chestSlots.Length} ô";
        }
        selectedCaption = ItemCaption(owner.SelectedStack.Item);
        cursor.Draw(owner.Model.Cursor, IsUpgraded(owner.Model.Cursor));
        cursor.Root.EnableInClassList("inv-held", owner.IsOpen && !owner.Model.Cursor.IsEmpty);
        sort.EnableInClassList("inv-disabled", !owner.Model.Cursor.IsEmpty);
        UpdateDetails();
    }

    private bool IsUpgraded(ItemStack stack) => !stack.IsEmpty && owner.Tools != null &&
        owner.Tools.IsUpgraded(InventoryCatalog.Instance.GetTool(stack.Item));

    private string ItemCaption(ItemData item) =>
        owner.Chest == null && item != null && item.edible && item.energyRestore > 0
            ? $"{item.displayName}   [{owner.FoodKeyLabel}] Ăn/uống  +{item.energyRestore} thể lực"
            : item?.displayName;

    private void UpdateDetails()
    {
        if (!owner.IsOpen) return;
        var focus = owner.Model.Cursor;
        if (focus.IsEmpty) focus = HoveredChestSlot >= 0
            ? owner.Chest.Contents[HoveredChestSlot] : owner.Model[FocusedSlot];
        var item = focus.Item;
        detailIcon.style.backgroundImage = item == null
            ? new StyleBackground(StyleKeyword.Null) : new StyleBackground(item.icon);
        title.text = item != null ? ItemCaption(item) : emptyTitle;
        description.text = item != null ? item.description : emptyDescription;
        capacity.text = item != null ? $"{focus.Count} / {item.maxStack}" : "";
        bool sellable = item != null && item.sellPrice > 0;
        coin.visible = sellable;
        price.text = sellable ? item.sellPrice.ToString() : "";
    }

    // The Input System measures from bottom-left, UI Toolkit from top-left.
    private Vector2 PanelPoint(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));

    public bool ContainsHud(Vector2 screen)
    {
        if (!IsAttached || owner.IsOpen) return false;
        var point = PanelPoint(screen);
        return hud.worldBound.Contains(point) || bag.worldBound.Contains(point);
    }

    public void UpdatePointer(Vector2 screen)
    {
        bool open = owner.IsOpen;
        var point = PanelPoint(screen);
        OverToggle = (open ? close : bag).worldBound.Contains(point);
        OverSort = open && sort.worldBound.Contains(point);
        bag.EnableInClassList("inv-hover", !open && OverToggle);
        close.EnableInClassList("inv-hover", open && OverToggle);
        sort.EnableInClassList("inv-hover", OverSort);
        if (open)
        {
            var local = root.WorldToLocal(point);
            cursor.Root.style.translate = new Translate(local.x, local.y);
        }

        int next = -1;
        if (hotbar.worldBound.Contains(point) || (open && grid.worldBound.Contains(point)))
        {
            int limit = open ? slots.Length : owner.Model.HotbarCount;
            for (int i = 0; i < limit; i++)
            {
                if (!owner.Model.IsUsable(i) || !slots[i].Root.worldBound.Contains(point)) continue;
                next = i;
                break;
            }
        }
        int nextChest = -1;
        if (owner.Chest != null && chestGrid.worldBound.Contains(point))
        {
            for (int i = 0; i < chestSlots.Length; i++)
                if (chestSlots[i].Root.worldBound.Contains(point)) { nextChest = i; break; }
        }
        if (next == HoveredSlot && nextChest == HoveredChestSlot) return;
        if (HoveredChestSlot >= 0) chestSlots[HoveredChestSlot].Root.RemoveFromClassList("inv-hover");
        HoveredChestSlot = nextChest;
        if (nextChest >= 0) chestSlots[nextChest].Root.AddToClassList("inv-hover");
        if (HoveredSlot >= 0) slots[HoveredSlot].Root.RemoveFromClassList("inv-hover");
        HoveredSlot = next;
        if (next >= 0) slots[next].Root.AddToClassList("inv-hover");
        UpdateDetails();
    }

    public void NotifySelection() => Notify(selectedCaption);

    public void NotifyAction(string message)
    {
        Notify(message);
        if (owner.IsOpen) help.text = message;
    }

    public void Notify(string message)
    {
        notice.text = message;
        noticeUntil = Time.unscaledTime + owner.NoticeDuration;
    }

    public void UpdateNotice()
    {
        if (Time.unscaledTime < noticeUntil) return;
        if (owner.IsOpen) help.text = CurrentHelp;
        else notice.text = OverToggle ? bag.tooltip : HoveredSlot == owner.SelectedSlot
            ? selectedCaption : HoveredSlot >= 0 ? owner.Model[HoveredSlot].Item?.displayName : "";
    }

    private readonly struct SlotBinding
    {
        public VisualElement Root { get; }
        private readonly VisualElement icon;
        private readonly Label count;
        private readonly VisualElement upgrade;

        public SlotBinding(VisualElement root)
        {
            Root = root;
            icon = root.Q("slot-icon");
            upgrade = root.Q("slot-upgrade");
            count = root.Q<Label>("slot-count");
        }

        public void Draw(ItemStack stack, bool upgraded)
        {
            icon.style.backgroundImage = stack.IsEmpty
                ? new StyleBackground(StyleKeyword.None) : new StyleBackground(stack.Item.icon);
            if (upgrade != null) upgrade.style.display = upgraded ? DisplayStyle.Flex : DisplayStyle.None;
            count.text = stack.Count > 1 ? stack.Count.ToString() : "";
        }
    }
}
