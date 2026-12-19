using System;
using System.Collections.Generic;

// Chỉ lưu mã dữ liệu và giá trị của phiên chơi, không lưu tham chiếu Unity hay tên hiển thị.
[Serializable]
public sealed class PlayerSnapshot
{
    [Serializable]
    public struct Slot
    {
        public string itemId;
        public int count;

        internal static Slot[] Capture(InventoryModel model, int capacity)
        {
            var result = new Slot[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var stack = model[i];
                if (!stack.IsEmpty) result[i] = new Slot { itemId = stack.Item.id, count = stack.Count };
            }
            return result;
        }

        internal static bool TryResolve(Slot[] saved, int capacity, InventoryCatalog catalog, out ItemStack[] stacks)
        {
            stacks = null;
            if (saved == null || saved.Length != capacity) return false;
            stacks = new ItemStack[capacity];
            for (int i = 0; i < saved.Length; i++)
            {
                var slot = saved[i];
                if (slot.count == 0 && string.IsNullOrEmpty(slot.itemId)) continue;
                if (slot.count <= 0 || string.IsNullOrWhiteSpace(slot.itemId)) return false;
                var item = catalog.GetItem(slot.itemId);
                if (item == null || slot.count > InventoryModel.StackLimit(item)) return false;
                stacks[i] = new ItemStack(item, slot.count);
            }
            return true;
        }
    }

    [Serializable]
    public struct Quest
    {
        public string id;
        public int progress;
    }

    public int toolUpgrades;
    public int journalRevision;
    public long balance;
    public int selectedSlot;
    public Slot[] slots;
    public Quest[] quests;
    public bool hasWatchedGrandpaCutscene;

    public static PlayerSnapshot Capture(PlayerInventory inventory, PlayerWallet wallet, PlayerJournal journal)
    {
        if (!inventory.Model.Cursor.IsEmpty)
            throw new InvalidOperationException("Return the held stack before saving.");

        var pages = journal.Definition.quests;
        var snapshot = new PlayerSnapshot
        {
            journalRevision = 1,
            toolUpgrades = inventory.GetComponent<PlayerToolController>().UpgradeMask,
            balance = wallet.Balance,
            hasWatchedGrandpaCutscene = journal.HasWatchedGrandpaCutscene,
            selectedSlot = inventory.SelectedSlot,
            slots = Slot.Capture(inventory.Model, InventoryModel.Capacity),
            quests = new Quest[pages.Length]
        };
        for (int i = 0; i < pages.Length; i++)
        {
            var page = pages[i];
            snapshot.quests[i] = new Quest { id = page.saveId, progress = journal.Progress(page) };
        }
        return snapshot;
    }

    public bool IsValid(InventoryCatalog catalog, PlayerJournal journal) =>
        TryResolve(catalog, journal, out _, out _);

    public void Restore(InventoryCatalog catalog, PlayerInventory inventory, PlayerWallet wallet, PlayerJournal journal)
    {
        if (!inventory.Model.Cursor.IsEmpty ||
            !TryResolve(catalog, journal, out var stacks, out var progress))
            throw new InvalidOperationException("Cannot restore player snapshot.");

        if (!wallet.TrySetBalance(balance, () =>
        {
            inventory.GetComponent<PlayerToolController>().UpgradeMask = toolUpgrades;
            inventory.RestoreSlots(stacks, selectedSlot);
            return true;
        }))
            throw new InvalidOperationException("A wallet transaction is in progress.");
        journal.RestoreProgress(progress, hasWatchedGrandpaCutscene);
    }

    // Kiểm tra toàn bộ túi và sổ trước khi cập nhật bất kỳ dữ liệu nào của người chơi.
    private bool TryResolve(InventoryCatalog catalog, PlayerJournal journal,
        out ItemStack[] stacks, out Dictionary<JournalQuest, int> progress)
    {
        stacks = null;
        progress = null;
        if (journalRevision < 0 || journalRevision > 1 ||
            toolUpgrades < 0 || toolUpgrades > PlayerToolController.MaxUpgradeMask ||
            balance < 0 || (uint)selectedSlot >= InventoryModel.HotbarSize ||
            catalog == null || catalog.items == null || journal == null || journal.Definition == null ||
            quests == null || journal.Definition.quests == null ||
            !Slot.TryResolve(slots, InventoryModel.Capacity, catalog, out stacks)) return false;

        var pages = new Dictionary<string, JournalQuest>();
        foreach (var page in journal.Definition.quests)
            if (page == null || page.requiredCount <= 0 || string.IsNullOrWhiteSpace(page.saveId) ||
                !pages.TryAdd(page.saveId, page)) return false;

        progress = new Dictionary<JournalQuest, int>();
        foreach (var saved in quests)
            if (saved.id == null || !pages.TryGetValue(saved.id, out var page) ||
                saved.progress < 0 || saved.progress > page.requiredCount ||
                !progress.TryAdd(page, saved.progress)) return false;
        // Bản lưu trước khi có chuồng không có cả tuyến chăn nuôi. Không chấp nhận
        // thiếu riêng lẻ một trang, trùng mã hoặc mất dữ liệu của ba tuyến cũ.
        if (journalRevision == 0)
        {
            foreach (var page in pages.Values)
                if (page.addedInExpansion && !progress.TryAdd(page, 0)) return false;
        }
        if (journalRevision == 0 && progress.Count != pages.Count)
        {
            foreach (var page in pages.Values)
                if (page.Line == JournalLine.Husbandry && !progress.TryAdd(page, 0)) return false;
        }
        return progress.Count == pages.Count;
    }
}
