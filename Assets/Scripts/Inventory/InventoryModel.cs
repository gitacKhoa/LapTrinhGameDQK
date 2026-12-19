using System;
using System.Collections.Generic;

// An empty stack is always default. ItemData is shared; quantities belong to stacks.
public readonly struct ItemStack
{
    public ItemData Item { get; }
    public int Count { get; }
    public bool IsEmpty => Item == null;

    public ItemStack(ItemData item, int count)
    {
        Item = count > 0 ? item : null;
        Count = Item != null ? count : 0;
    }
}

public sealed class InventoryModel
{
    // Kích thước cố định của Inventory.uxml và định dạng PlayerSnapshot.
    public const int HotbarSize = 9;
    public const int Capacity = HotbarSize * 4;
    public const int BackpackSize = Capacity - HotbarSize;

    private readonly ItemStack[] slots = new ItemStack[Capacity];
    private readonly int configuredHotbar, configuredBackpack;
    private ItemStack cursor;
    private int origin;

    public InventoryModel() : this(HotbarSize, BackpackSize) { }

    public InventoryModel(int hotbarCount, int backpackCount)
    {
        HotbarCount = configuredHotbar = Math.Clamp(hotbarCount, 1, HotbarSize);
        BackpackCount = configuredBackpack = Math.Clamp(backpackCount, 0, BackpackSize);
    }

    public int HotbarCount { get; private set; }
    public int BackpackCount { get; private set; }
    public int UsableCapacity => HotbarCount + BackpackCount;
    private int BackpackEnd => HotbarSize + BackpackCount;
    internal bool IsUsable(int index) =>
        (uint)index < HotbarCount || (index >= HotbarSize && index < BackpackEnd);

    public event Action Changed;
    public ItemStack this[int index] => slots[index];
    public ItemStack Cursor => cursor;

    // Không dồn ô trong bản lưu cũ: mở đủ chỗ cho cả vật phẩm và ô đang chọn.
    internal void RestoreSlots(ItemStack[] restored, int selected)
    {
        HotbarCount = Math.Max(configuredHotbar, selected + 1);
        BackpackCount = configuredBackpack;
        for (int i = 0; i < restored.Length; i++)
        {
            if (restored[i].IsEmpty) continue;
            if (i < HotbarSize) HotbarCount = Math.Max(HotbarCount, i + 1);
            else BackpackCount = Math.Max(BackpackCount, i - HotbarSize + 1);
        }
        restored.CopyTo(slots, 0);
        Changed?.Invoke();
    }

    // Bản xem trước chế tạo phải có cùng giới hạn với túi thật, kể cả sau khi nạp game.
    internal void CopySlotsFrom(InventoryModel source)
    {
        HotbarCount = source.HotbarCount;
        BackpackCount = source.BackpackCount;
        source.slots.CopyTo(slots, 0);
        Changed?.Invoke();
    }

    internal int AddStartingStack(ItemData item, int count, bool backpackOnly)
    {
        int left = Add(item, count, backpackOnly);
        if (left > 0 && backpackOnly) left = Add(item, left);
        if (left == 0 || item == null) return left;

        // Chỉ đồ khởi đầu được mở thêm ô, không tăng sức chứa khi nhặt hoặc mua.
        int needed = 1 + (left - 1) / StackLimit(item);
        int extra = Math.Min(needed, BackpackSize - BackpackCount);
        BackpackCount += extra;
        HotbarCount += Math.Min(needed - extra, HotbarSize - HotbarCount);
        return Add(item, left);
    }

    // Không tính chồng đang kéo: các giao dịch chỉ thao tác với ô thật trong túi.
    public long CountOf(ItemData item)
    {
        if (item == null) return 0;
        long total = 0;
        foreach (var slot in slots)
            if (slot.Item == item) total += slot.Count;
        return total;
    }

    public bool CanAdd(ItemData item, int count)
    {
        if (item == null || count <= 0 || !cursor.IsEmpty) return false;
        int limit = StackLimit(item);
        for (int i = 0; i < BackpackEnd; i++)
        {
            if (!IsUsable(i)) continue;
            var slot = slots[i];
            if (!slot.IsEmpty && slot.Item != item) continue;
            count -= Math.Max(0, limit - slot.Count);
            if (count <= 0) return true;
        }
        return false;
    }

    // Khác nhặt đồ, mua bán phải chuyển đủ cả lô hoặc không thay đổi ô nào.
    public bool TryAddExact(ItemData item, int count) =>
        CanAdd(item, count) && Add(item, count) == 0;

    public bool TryTakeExact(ItemData item, int count)
    {
        if (count <= 0 || !cursor.IsEmpty || CountOf(item) < count) return false;
        // Ưu tiên lấy từ cuối túi, giữ thanh công cụ ổn định khi còn đủ hàng.
        for (int i = Capacity - 1; i >= 0 && count > 0; i--)
        {
            if (slots[i].Item != item) continue;
            int take = Math.Min(count, slots[i].Count);
            Remove(ref slots[i], take);
            count -= take;
        }
        Changed?.Invoke();
        return true;
    }

    // Return only the amount that did not fit, so a partial pickup stays in the world.
    public int Add(ItemData item, int count, bool backpackOnly = false)
    {
        if (item == null || count <= 0) return Math.Max(0, count);
        var incoming = new ItemStack(item, count);
        Insert(ref incoming, backpackOnly ? HotbarSize : 0, BackpackEnd);
        if (incoming.Count != count) Changed?.Invoke();
        return incoming.Count;
    }

    public void LeftClick(int index) => Click(index, false);
    public void RightClick(int index) => Click(index, true);

    private void Click(int index, bool split)
    {
        if (!IsUsable(index)) return;
        ref ItemStack slot = ref slots[index];
        if (cursor.IsEmpty)
        {
            if (slot.IsEmpty) return;
            origin = index;
            cursor = Remove(ref slot, split ? slot.Count - slot.Count / 2 : slot.Count);
        }
        else if (!slot.IsEmpty && slot.Item != cursor.Item)
        {
            if (split) return;
            (cursor, slot) = (slot, cursor);
        }
        else if (!Place(ref cursor, ref slot, split ? 1 : cursor.Count))
            return;

        Changed?.Invoke();
    }

    // A full bag after swapping a split stack can leave a remainder. Never discard it.
    public bool ReturnCursor()
    {
        if (cursor.IsEmpty) return true;
        int before = cursor.Count;
        Place(ref cursor, ref slots[origin], cursor.Count);
        Insert(ref cursor, 0, BackpackEnd);
        if (cursor.Count != before) Changed?.Invoke();
        return cursor.IsEmpty;
    }

    internal int TransferTo(int index, InventoryModel destination, int amount)
    {
        if (destination == null || destination == this || amount <= 0 || !IsUsable(index) ||
            !cursor.IsEmpty || !destination.cursor.IsEmpty || slots[index].IsEmpty) return 0;

        var source = slots[index];
        int requested = Math.Min(amount, source.Count);
        var incoming = new ItemStack(source.Item, requested);
        destination.Insert(ref incoming, 0, destination.BackpackEnd);
        int moved = requested - incoming.Count;
        if (moved == 0) return 0;

        // Mọi listener chỉ thấy số lượng sau khi cả hai bên đã cập nhật.
        Remove(ref slots[index], moved);
        Changed?.Invoke();
        destination.Changed?.Invoke();
        return moved;
    }

    public void QuickMove(int index)
    {
        if (!IsUsable(index) || !cursor.IsEmpty || slots[index].IsEmpty) return;
        int before = slots[index].Count;
        if (index < HotbarSize) Insert(ref slots[index], HotbarSize, BackpackEnd);
        else Insert(ref slots[index], 0, HotbarCount);
        if (slots[index].Count != before) Changed?.Invoke();
    }

    public void SortBackpack()
    {
        if (!cursor.IsEmpty) return;
        // Fold each stack into the already compacted prefix; the hotbar is pinned.
        for (int i = HotbarSize + 1; i < BackpackEnd; i++)
            Insert(ref slots[i], HotbarSize, i);
        Array.Sort(slots, HotbarSize, BackpackCount, BackpackOrder);
        Changed?.Invoke();
    }

    private static readonly IComparer<ItemStack> BackpackOrder = Comparer<ItemStack>.Create((a, b) =>
    {
        if (a.IsEmpty || b.IsEmpty) return a.IsEmpty.CompareTo(b.IsEmpty);
        int result = a.Item.category.CompareTo(b.Item.category);
        if (result != 0) return result;
        result = string.Compare(a.Item.displayName, b.Item.displayName, StringComparison.OrdinalIgnoreCase);
        if (result != 0) return result;
        result = string.CompareOrdinal(a.Item.id, b.Item.id);
        return result != 0 ? result : b.Count.CompareTo(a.Count);
    });

    public ItemStack Take(int index, int count) =>
        IsUsable(index) ? TakeFrom(ref slots[index], count) : default;

    public ItemStack TakeCursor(int count) => TakeFrom(ref cursor, count);

    private ItemStack TakeFrom(ref ItemStack source, int count)
    {
        if (source.IsEmpty || count <= 0) return default;
        var taken = Remove(ref source, Math.Min(count, source.Count));
        Changed?.Invoke();
        return taken;
    }

    private static ItemStack Remove(ref ItemStack source, int count)
    {
        var taken = new ItemStack(source.Item, count);
        source = new ItemStack(source.Item, source.Count - count);
        return taken;
    }

    // Merge across the whole range before using its first empty slot.
    private void Insert(ref ItemStack source, int start, int end)
    {
        for (int i = start; i < end && !source.IsEmpty; i++)
            if (IsUsable(i) && !slots[i].IsEmpty) Place(ref source, ref slots[i], source.Count);
        for (int i = start; i < end && !source.IsEmpty; i++)
            if (IsUsable(i) && slots[i].IsEmpty) Place(ref source, ref slots[i], source.Count);
    }

    internal static int StackLimit(ItemData item) => Math.Max(1, item.maxStack);

    private static bool Place(ref ItemStack source, ref ItemStack target, int count)
    {
        if (!target.IsEmpty && target.Item != source.Item) return false;
        var item = source.Item;
        int limit = StackLimit(item);
        int moved = Math.Min(count, limit - target.Count);
        if (moved <= 0) return false;
        target = new ItemStack(item, target.Count + moved);
        source = new ItemStack(item, source.Count - moved);
        return true;
    }
}
