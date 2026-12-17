using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerJournal : MonoBehaviour
{
    [SerializeField] private JournalDefinition definition;

    private readonly Dictionary<JournalQuest, int> progress = new();
    private readonly List<JournalQuest> tracked = new();

    public JournalDefinition Definition => definition;
    public JournalEvents Events { get; } = new();
    public event Action Changed;

    private void OnEnable()
    {
        if (definition == null || definition.quests == null) return;
        // Theo dõi mọi trang từ đầu: công việc làm trước khi mở sổ không bị bỏ qua.
        foreach (var quest in definition.quests)
            if (quest != null && quest.requiredCount > 0 && progress.TryAdd(quest, 0))
                tracked.Add(quest);

        Events.Recorded += Record;
    }

    private void OnDisable() => Events.Recorded -= Record;

    public int Progress(JournalQuest quest) =>
        quest != null && progress.TryGetValue(quest, out var value) ? value : 0;

    public bool IsComplete(JournalQuest quest) =>
        quest != null && quest.requiredCount > 0 && Progress(quest) >= quest.requiredCount;

    internal void RestoreProgress(IReadOnlyDictionary<JournalQuest, int> restored)
    {
        bool changed = false;
        foreach (var entry in restored)
        {
            // Có thể nạp trước OnEnable khi khởi tạo người chơi từ bản lưu.
            if (!progress.TryGetValue(entry.Key, out int previous)) tracked.Add(entry.Key);
            changed |= previous != entry.Value;
            progress[entry.Key] = entry.Value;
        }
        if (changed) Changed?.Invoke();
    }

    private void Record(JournalEvent signal)
    {
        bool changed = false;
        foreach (var quest in tracked)
        {
            if (quest == null || IsComplete(quest) || !quest.Matches(signal)) continue;
            progress[quest]++;
            changed = true;
        }

        // Chỉ làm mới UI một lần sau khi tất cả các trang đã nhận sự kiện.
        if (changed) Changed?.Invoke();
    }
}
