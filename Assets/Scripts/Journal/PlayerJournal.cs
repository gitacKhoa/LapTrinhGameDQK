using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerJournal : MonoBehaviour
{
    [SerializeField] private JournalDefinition definition;

    private readonly Dictionary<JournalQuest, int> progress = new();

    public JournalDefinition Definition => definition;
    public JournalEvents Events { get; } = new();
    public event Action Changed;

    private void OnEnable()
    {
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

    internal void RestoreProgress(IReadOnlyDictionary<JournalQuest, int> restored)
    {
        bool changed = false;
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
            progress[quest]++;
            Changed?.Invoke();
            // Một thao tác không thể tiếp tục tính cho trang vừa mở.
            return;
        }
    }
}
