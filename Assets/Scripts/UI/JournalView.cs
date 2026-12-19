using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class JournalView : MenuView
{
    private readonly PlayerJournal journal;
    private readonly Action turnPage;
    private readonly MenuText copy;
    private readonly Button back, next, jump;
    private readonly Label chapter, title, story, pageNumber, finished, progress, status, objective, reward;
    private readonly VisualElement task, done, fill, locked;
    private readonly Dictionary<JournalLine, (Button button, Label count)> lines = new();
    // Index 0 là lá thư, không phải một nhiệm vụ hay một món đồ.
    private int page;
    private JournalDefinition Book => journal.Definition;

    public JournalView(VisualElement root, PlayerJournal journal, MenuText copy, Action close, Action turnPage) : base(root)
    {
        this.journal = journal;
        this.turnPage = turnPage;
        this.copy = copy;
        root.Q<Label>("journal-title").text = Book.title;
        chapter = root.Q<Label>("chapter");
        reward = root.Q<Label>("quest-reward");
        title = root.Q<Label>("page-title");
        story = root.Q<Label>("story");
        pageNumber = root.Q<Label>("page-number");
        finished = root.Q<Label>("finished");
        progress = root.Q<Label>("progress");
        status = root.Q<Label>("quest-status");
        objective = root.Q<Label>("objective");
        task = root.Q("task");
        done = root.Q("done-mark");
        locked = root.Q("lock-mark");
        fill = root.Q("fill");
        BindLine(JournalLine.Farming, "line-farming");
        BindLine(JournalLine.Interaction, "line-interaction");
        BindLine(JournalLine.Exploration, "line-exploration");
        BindLine(JournalLine.Husbandry, "line-husbandry");
        back = Listen("page-back", () => Turn(-1));
        next = Listen("page-next", () => Turn(1));
        jump = Listen("first-open", FirstIncomplete);
        Listen("journal-close", close);
    }

    private void BindLine(JournalLine line, string name)
    {
        var button = Listen(name, () => OpenLine(line));
        lines.Add(line, (button, button.Q<Label>(className: "line-count")));
    }

    private void OpenLine(JournalLine line)
    {
        // Tuyến đã xong mở ở trang cuối. Tuyến đang làm mở ngay việc hiện tại.
        int destination = page;
        for (int i = 0; i < Book.quests.Length; i++)
        {
            var quest = Book.quests[i];
            if (quest.Line != line) continue;
            destination = i + 1;
            if (!journal.IsComplete(quest)) break;
        }
        GoTo(destination);
    }

    public void Open()
    {
        SetOpen(true);
        turnPage?.Invoke();
        Refresh();
    }

    public void Turn(int direction) => GoTo(Mathf.Clamp(page + direction, 0, Book.quests.Length));

    private void GoTo(int destination)
    {
        if (!IsOpen || page == destination) return;
        page = destination;
        turnPage?.Invoke();
        Refresh();
    }

    private void FirstIncomplete()
    {
        int index = Array.FindIndex(Book.quests, q => q != null && !journal.IsComplete(q));
        if (index < 0) return;
        GoTo(index + 1);
    }

    public void Refresh()
    {
        int total = Book.quests.Length;
        var current = page > 0 ? Book.quests[page - 1] : null;
        int count = 0;
        foreach (var line in lines)
        {
            int length = 0, completedCount = 0;
            foreach (var quest in Book.quests)
            {
                if (quest.Line != line.Key) continue;
                length++;
                if (journal.IsComplete(quest)) completedCount++;
            }
            count += completedCount;
            line.Value.button.SetEnabled(length > 0);
            line.Value.button.EnableInClassList("green", current != null && current.Line == line.Key);
            line.Value.count.text = $"{completedCount} / {length}";
        }
        finished.text = $"{count} / {total}";
        pageNumber.text = $"{page + 1} / {total + 1}";
        jump.SetEnabled(count < total);
        back.SetEnabled(page > 0);
        next.SetEnabled(page < total);
        task.EnableInClassList("is-hidden", current == null);
        chapter.text = current == null ? copy.letter : current.category;
        reward.text = current == null ? string.Empty : $"Thưởng {current.GoldReward} vàng";
        title.text = current == null ? Book.letterTitle : current.title;
        story.text = current == null ? Book.letter : current.description;
        if (current == null && journal.AllQuestsComplete)
            story.text += journal.HasWatchedGrandpaCutscene
                ? "\n\n✓ Đã nhận quà của ông tại Hoa Mộc Thôn."
                : "\n\nDân làng đang đợi cháu trên đường vào chợ từ phía tây.";
        if (current == null) return;

        var previous = journal.BlockingQuest(current);
        bool isLocked = previous != null;
        task.EnableInClassList("locked", isLocked);
        locked.EnableInClassList("is-hidden", !isLocked);
        int value = journal.Progress(current);
        bool completed = journal.IsComplete(current);
        objective.text = isLocked ? $"Hoàn thành “{previous.title}” trước." : current.objective;
        progress.text = $"{value} / {current.requiredCount}";
        status.text = isLocked ? "Chưa mở khóa" : completed ? copy.completed : copy.inProgress;
        done.EnableInClassList("is-hidden", !completed);
        fill.style.width = Length.Percent(100f * value / Mathf.Max(1, current.requiredCount));
    }
}
