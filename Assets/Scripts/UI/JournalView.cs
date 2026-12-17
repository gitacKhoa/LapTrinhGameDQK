using System;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class JournalView : MenuView
{
    private readonly PlayerJournal journal;
    private readonly MenuText copy;
    private readonly Button back, next, jump;
    private readonly Label chapter, title, story, pageNumber, finished, progress, status, objective;
    private readonly VisualElement task, done, fill;
    // Index 0 là lá thư, không phải một nhiệm vụ hay một món đồ.
    private int page;
    private JournalDefinition Book => journal.Definition;

    public JournalView(VisualElement root, PlayerJournal journal, MenuText copy, Action close) : base(root)
    {
        this.journal = journal;
        this.copy = copy;
        root.Q<Label>("journal-title").text = Book.title;
        chapter = root.Q<Label>("chapter");
        title = root.Q<Label>("page-title");
        story = root.Q<Label>("story");
        pageNumber = root.Q<Label>("page-number");
        finished = root.Q<Label>("finished");
        progress = root.Q<Label>("progress");
        status = root.Q<Label>("quest-status");
        objective = root.Q<Label>("objective");
        task = root.Q("task");
        done = root.Q("done-mark");
        fill = root.Q("fill");
        back = Listen("page-back", () => Turn(-1));
        next = Listen("page-next", () => Turn(1));
        jump = Listen("first-open", FirstIncomplete);
        Listen("journal-close", close);
    }

    public void Open()
    {
        SetOpen(true);
        Refresh();
    }

    public void Turn(int direction)
    {
        page = Mathf.Clamp(page + direction, 0, Book.quests.Length);
        Refresh();
    }

    private void FirstIncomplete()
    {
        int index = Array.FindIndex(Book.quests, q => q != null && !journal.IsComplete(q));
        if (index < 0) return;
        page = index + 1;
        Refresh();
    }

    public void Refresh()
    {
        int total = Book.quests.Length;
        int count = 0;
        foreach (var quest in Book.quests)
            if (journal.IsComplete(quest)) count++;
        finished.text = $"{count} / {total}";
        pageNumber.text = $"{page + 1} / {total + 1}";
        jump.SetEnabled(count < total);
        back.SetEnabled(page > 0);
        next.SetEnabled(page < total);
        var current = page > 0 ? Book.quests[page - 1] : null;
        task.EnableInClassList("is-hidden", current == null);
        chapter.text = current == null ? copy.letter : current.category;
        title.text = current == null ? Book.letterTitle : current.title;
        story.text = current == null ? Book.letter : current.description;
        if (current == null) return;

        int value = journal.Progress(current);
        bool completed = journal.IsComplete(current);
        objective.text = current.objective;
        progress.text = $"{value} / {current.requiredCount}";
        status.text = completed ? copy.completed : copy.inProgress;
        done.EnableInClassList("is-hidden", !completed);
        fill.style.width = Length.Percent(100f * value / Mathf.Max(1, current.requiredCount));
    }
}
