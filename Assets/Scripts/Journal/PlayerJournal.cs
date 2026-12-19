using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(PlayerWallet))]
public sealed class PlayerJournal : MonoBehaviour
{
    [SerializeField] private JournalDefinition definition;
    private PlayerWallet wallet;

    private readonly Dictionary<JournalQuest, int> progress = new();

    public JournalDefinition Definition => definition;
    public bool HasWatchedGrandpaCutscene { get; private set; }
    internal bool AllQuestsComplete
    {
        get
        {
            if (definition == null || definition.quests == null || definition.quests.Length == 0) return false;
            foreach (var quest in definition.quests)
                if (!IsComplete(quest)) return false;
            return true;
        }
    }
    public JournalEvents Events { get; } = new();
    public event Action Changed;
    internal event Action<JournalQuest> Rewarded;

    private void OnEnable()
    {
        wallet = GetComponent<PlayerWallet>();
        if (definition == null || definition.quests == null) return;
        foreach (var quest in definition.quests)
            if (quest != null && quest.requiredCount > 0) progress.TryAdd(quest, 0);

        Events.Recorded += Record;
    }

    private void OnDisable() => Events.Recorded -= Record;

    public int Progress(JournalQuest quest) =>
        quest != null && progress.TryGetValue(quest, out var value) ? value : 0;

    // Save cũ có thể đã hoàn thành một trang ở giữa tuyến. Giữ nguyên số đếm đó
    // nhưng chỉ công nhận trang khi tất cả các việc trước nó đã xong.
    internal JournalQuest BlockingQuest(JournalQuest quest)
    {
        if (quest.Line == JournalLine.Exploration) return null;
        foreach (var earlier in definition.quests)
        {
            if (earlier == quest) break;
            if (earlier != null && earlier.Line == quest.Line && Progress(earlier) < earlier.requiredCount)
                return earlier;
        }
        return null;
    }

    public bool IsUnlocked(JournalQuest quest) =>
        quest != null && progress.ContainsKey(quest) && BlockingQuest(quest) == null;

    public bool IsComplete(JournalQuest quest) =>
        IsUnlocked(quest) && Progress(quest) >= quest.requiredCount;

    internal bool TryReceiveGrandpaGift(InventoryModel bag, ItemData gift, int count)
    {
        if (HasWatchedGrandpaCutscene || !AllQuestsComplete || !bag.TryAddExact(gift, count)) return false;
        HasWatchedGrandpaCutscene = true;
        Changed?.Invoke();
        return true;
    }

    internal void RestoreProgress(IReadOnlyDictionary<JournalQuest, int> restored, bool watched = false)
    {
        bool changed = HasWatchedGrandpaCutscene != watched;
        HasWatchedGrandpaCutscene = watched;
        foreach (var entry in restored)
        {
            progress.TryGetValue(entry.Key, out int previous);
            changed |= previous != entry.Value;
            progress[entry.Key] = entry.Value;
        }
        if (changed) Changed?.Invoke();
    }

    private void Record(JournalEvent signal)
    {
        foreach (var quest in definition.quests)
        {
            if (quest == null || !quest.Matches(signal) || !IsUnlocked(quest) ||
                Progress(quest) >= quest.requiredCount) continue;
            // Chỉ trả thưởng khi thao tác mới vừa đạt mục tiêu. Tải game khôi phục cả ví và sổ.
            if (++progress[quest] == quest.requiredCount)
            {
                if (!wallet.TryCredit(quest.GoldReward))
                {
                    progress[quest]--;
                    Debug.LogError($"Không thể cộng {quest.GoldReward} vàng cho nhiệm vụ “{quest.title}”.", this);
                    return;
                }
                Rewarded?.Invoke(quest);
            }
            Changed?.Invoke();
            // Một thao tác không thể tiếp tục tính cho trang vừa mở.
            return;
        }
    }
}
