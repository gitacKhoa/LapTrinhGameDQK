using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One overlay per player. Some maps have no EventSystem, so hit-test the same rects
// for inventory actions and for suppressing clicks through the HUD into the world.
internal sealed class InventoryView
{
    private const int Columns = InventoryModel.HotbarSize;
    private const int Pitch = 76;
    private static readonly Color Ink = new Color32(58, 38, 32, 255);
    private static readonly Color Cream = new Color32(255, 244, 218, 255);
    private static readonly Color Gold = new Color32(255, 218, 119, 255);

    private readonly PlayerInventory owner;
    private readonly InventoryCatalog art;
    private readonly RectTransform canvas, hud, modal, panel, row;
    private readonly Image bag, close, sort, detailIcon, coin;
    private readonly Text usage, title, description, price, capacity, notice;
    private readonly Slot[] slots = new Slot[InventoryModel.Capacity];
    private readonly Slot cursor;
    private float noticeUntil;

    public GameObject Root { get; }
    public int HoveredSlot { get; private set; } = -1;
    public bool OverToggle { get; private set; }
    public bool OverSort { get; private set; }

    public InventoryView(PlayerInventory owner, InventoryCatalog art)
    {
        this.owner = owner;
        this.art = art;
        var root = new GameObject("Inventory UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Root = root;
        SceneManager.MoveGameObjectToScene(root, owner.gameObject.scene);
        canvas = (RectTransform)root.transform;
        var overlay = root.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 50;
        overlay.pixelPerfect = true;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        hud = Picture(canvas, "Hotbar", art.plate, 0, 64, 706, 98).rectTransform;
        hud.anchorMin = hud.anchorMax = new Vector2(0.5f, 0);
        bag = Picture(hud, "Open bag", art.bagButton, 401, 0, 80, 80);
        Picture(bag.transform, "Backpack", art.bag, 0, 2, 48, 48);
        var key = Picture(bag.transform, "Key", art.keycap, 27, -25, 26, 26);
        Label(key.transform, "E", 0, 1, 24, 17, Ink);

        var shade = Picture(canvas, "Inventory", null, 0, 0, 0, 0);
        shade.color = new Color32(18, 13, 25, 158);
        modal = shade.rectTransform;
        modal.anchorMin = Vector2.zero;
        modal.anchorMax = Vector2.one;
        panel = Picture(modal, "Backpack", art.panel, 0, 20, 748, 576).rectTransform;
        Picture(panel, "Bag", art.bag, -313, 216, 56, 56);
        Label(panel, "Túi đồ", -268, 216, 120, 34, Ink, TextAnchor.MiddleLeft);
        usage = Label(panel, "", -142, 214, 180, 20, new Color32(130, 86, 56, 255), TextAnchor.MiddleLeft);
        sort = Picture(panel, "Sort bag", art.sortButton, 194, 216, 152, 50);
        Label(sort.transform, "Sắp xếp", 0, 2, 140, 22, Ink);
        close = Picture(panel, "Close", art.keycap, 316, 216, 48, 48);
        Picture(close.transform, "Cross", art.close, 0, 2, 32, 32);

        for (int i = Columns; i < slots.Length; i++)
            slots[i] = new Slot(this, panel, i, 142 - (i / Columns - 1) * Pitch);

        Label(panel, "Thanh nhanh", -338, -70, 152, 21, Ink, TextAnchor.MiddleLeft);
        Picture(panel, "Divider", art.divider, 76, -70, 522, 6);
        row = Rect(hud, "Slots", 0, 0, 680, 72);
        for (int i = 0; i < Columns; i++) slots[i] = new Slot(this, row, i, 0);

        var info = Picture(panel, "Item details", art.plate, 0, -214, 680, 82).transform;
        detailIcon = Picture(info, "Item", null, -296, 0, 48, 48);
        title = Label(info, "", -254, 13, 400, 22, Gold, TextAnchor.MiddleLeft);
        description = Label(info, "", -254, -14, 450, 18, Cream, TextAnchor.MiddleLeft, false);
        capacity = Label(info, "", 310, 12, 145, 18, Cream, TextAnchor.MiddleRight);
        coin = Picture(info, "Coin", art.coin, 298, -13, 24, 24);
        price = Label(info, "", 279, -13, 100, 18, Gold, TextAnchor.MiddleRight);
        var help = Label(panel, "Trái: di chuyển     Phải: tách / đặt 1     Shift + trái: chuyển nhanh     Q: thả     Esc: đóng",
            0, -318, 920, 18, Cream);
        Outline(help);
        notice = Label(hud, "", 0, 76, 500, 22, Cream);
        Outline(notice);
        cursor = new Slot(this, canvas, -1, 0);
        SetOpen(false);
    }

    public void SetOpen(bool open)
    {
        HoveredSlot = -1;
        OverToggle = OverSort = false;
        row.SetParent(open ? panel : hud, false);
        row.anchoredPosition = new Vector2(0, open ? -130 : 0);
        modal.gameObject.SetActive(open);
        hud.gameObject.SetActive(!open);
        Notify(null);
        Refresh();
    }

    public void Refresh()
    {
        int used = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ItemStack stack = owner.Model[i];
            if (!stack.IsEmpty) used++;
            slots[i].Draw(stack, i == owner.SelectedSlot, i == HoveredSlot);
        }
        usage.text = $"{used} / {slots.Length} ô";
        cursor.Draw(owner.Model.Cursor, false, false);
        UpdateDetails();
    }

    private void UpdateDetails()
    {
        if (!owner.IsOpen) return;
        sort.sprite = !owner.Model.Cursor.IsEmpty ? art.sortDisabled : OverSort ? art.sortHover : art.sortButton;
        var focus = owner.Model.Cursor;
        if (focus.IsEmpty) focus = HoveredSlot >= 0 ? owner.Model[HoveredSlot] : owner.SelectedStack;
        var item = focus.Item;
        detailIcon.sprite = item != null ? item.icon : art.bag;
        title.text = item != null ? item.displayName : "Ô trống";
        description.text = item != null ? item.description : "Chọn một vật phẩm để xem thông tin.";
        capacity.text = item != null ? $"{focus.Count} / {item.maxStack}" : "";
        bool sellable = item != null && item.sellPrice > 0;
        coin.enabled = sellable;
        price.text = sellable ? item.sellPrice.ToString() : "";
    }

    public bool ContainsHud(Vector2 position) =>
        Hit(hud, position) || Hit(bag.rectTransform, position);

    public void UpdatePointer(Vector2 position)
    {
        bool open = owner.IsOpen;
        OverToggle = Hit(open ? close.rectTransform : bag.rectTransform, position);
        OverSort = open && Hit(sort.rectTransform, position);
        bag.sprite = !open && OverToggle ? art.bagHover : art.bagButton;
        close.color = open && OverToggle ? new Color32(255, 208, 177, 255) : Color.white;
        if (owner.Model.Cursor.IsEmpty)
            sort.sprite = OverSort ? art.sortHover : art.sortButton;
        if (open)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, position, null, out var local);
            cursor.Rect.anchoredPosition = local;
        }

        int next = -1;
        if (Hit(open ? panel : row, position))
        {
            int limit = open ? slots.Length : Columns;
            for (int i = 0; i < limit; i++)
                if (Hit(slots[i].Rect, position)) { next = i; break; }
        }
        if (next == HoveredSlot) return;
        if (HoveredSlot >= 0) slots[HoveredSlot].Highlight(false);
        HoveredSlot = next;
        if (next >= 0) slots[next].Highlight(true);
        UpdateDetails();
    }

    public void Notify(string message)
    {
        notice.text = message;
        noticeUntil = Time.unscaledTime + 1.6f;
    }

    public void UpdateNotice()
    {
        if (!owner.IsOpen && Time.unscaledTime >= noticeUntil)
            notice.text = OverToggle ? "Túi đồ  [E]" : HoveredSlot >= 0
                ? owner.Model[HoveredSlot].Item?.displayName : "";
    }

    private sealed class Slot
    {
        private readonly InventoryCatalog art;
        private readonly Image frame, icon, highlight;
        private readonly Text count;
        public RectTransform Rect { get; }

        public Slot(InventoryView view, Transform parent, int index, float y)
        {
            art = view.art;
            if (index < 0) Rect = InventoryView.Rect(parent, "Held stack", 0, 0, 72, 72);
            else
            {
                frame = Picture(parent, $"Slot {index + 1}", art.slot, (index % Columns - 4) * Pitch, y, 72, 72);
                Rect = frame.rectTransform;
                highlight = Picture(Rect, "Hover", null, 0, 0, 58, 58);
                highlight.color = new Color32(255, 237, 156, 48);
            }
            icon = Picture(Rect, "Icon", null, 0, 0, 48, 48);
            if (index >= 0 && index < Columns)
                Outline(view.Label(Rect, (index + 1).ToString(), -21, 20, 20, 16, Cream));
            count = view.Label(Rect, "", 27, -18, 54, 18, Color.white, TextAnchor.MiddleRight);
            Outline(count);
        }

        public void Highlight(bool on) => highlight.enabled = on;

        public void Draw(ItemStack stack, bool selected, bool hovered)
        {
            if (frame == null) Rect.gameObject.SetActive(!stack.IsEmpty);
            else
            {
                frame.sprite = selected ? art.selectedSlot : art.slot;
                Highlight(hovered);
            }
            icon.enabled = !stack.IsEmpty;
            icon.sprite = stack.Item?.icon;
            count.text = stack.Count > 1 ? stack.Count.ToString() : "";
        }
    }

    private static bool Hit(RectTransform rect, Vector2 point) =>
        RectTransformUtility.RectangleContainsScreenPoint(rect, point, null);

    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
    {
        var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.sprite = sprite;
        if (sprite != null && sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
            // Three screen pixels per source pixel, including 9-slice edges.
            image.pixelsPerUnitMultiplier = 100f / (sprite.pixelsPerUnit * 3);
        }
        return image;
    }

    private Text Label(Transform parent, string value, float x, float y, float width, int size,
        Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
    {
        if (align == TextAnchor.MiddleLeft) x += width / 2;
        if (align == TextAnchor.MiddleRight) x -= width / 2;
        var label = Rect(parent, "Label", x, y, width, size * 1.6f).gameObject.AddComponent<Text>();
        label.raycastTarget = false;
        label.font = art.font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = align;
        label.color = color;
        label.supportRichText = false;
        label.text = value;
        return label;
    }

    private static void Outline(Text label)
    {
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(36, 20, 17, 255);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }
}
