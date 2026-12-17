using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Kiểm tra trên bản sao prefab trong preview scene, không lưu trạng thái về asset gốc.
public static class JournalValidation
{
    [MenuItem("Tools/Living Farm/Validate Journal")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run journal validation outside Play Mode.");

        int checks = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Journal: " + label);
            checks++;
        }

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            var journal = CreateJournal(player, scene);
            var other = CreateJournal(player, scene);
            var book = journal.Definition;
            Check(book != null && book == other.Definition && HasText(book.title, book.letterTitle, book.letter),
                "Player prefab must reference the journal with an opening letter");
            var pages = book.quests;
            Check(pages != null && pages.Length > 0 && pages.Distinct().Count() == pages.Length,
                "Quest pages must be unique");
            Check(pages.All(p => p != null && p.requiredCount > 0 &&
                HasText(p.title, p.description, p.category, p.objective)), "Quest text and goals");
            Check(pages.All(p => HasText(p.saveId)) && pages.Select(p => p.saveId).Distinct().Count() == pages.Length,
                "Every journal quest must have a unique save ID");
            Check(pages.OfType<InteractionQuest>().Any() && pages.OfType<ExplorationQuest>().Any() &&
                pages.OfType<FarmQuest>().Any(), "Missing quest family");

            int changes = 0;
            journal.Changed += () => changes++;
            var visitor = pages.OfType<InteractionQuest>().First();
            var area = pages.OfType<ExplorationQuest>().First();
            Check(visitor.target != null && area.target != null, "Unassigned target");
            journal.Events.Interact(area.target);
            journal.Events.Explore(visitor.target);
            journal.Events.Interact(null);
            journal.Events.Explore(null);
            Check(changes == 0, "Wrong event kind or missing target must not count");

            Invoke(journal, "OnDisable");
            journal.Events.Interact(visitor.target);
            Check(changes == 0 && journal.Progress(visitor) == 0, "Disabled journal ignores events");
            Invoke(journal, "OnEnable");

            // Đọc theo thứ tự ngược để phát hiện các nhiệm vụ âm thầm khóa theo trang.
            foreach (var page in pages.Reverse())
            {
                var original = EditorJsonUtility.ToJson(page);
                Check(journal.Progress(page) == 0 && !journal.IsComplete(page), "Unexpected progress: " + page.name);
                for (int i = 0; i < page.requiredCount; i++)
                {
                    int before = changes;
                    Perform(journal.Events, page);
                    Check(changes == before + 1 && journal.Progress(page) == i + 1 &&
                        journal.IsComplete(page) == (i + 1 == page.requiredCount), "Progress: " + page.name);
                }

                int completed = changes;
                Perform(journal.Events, page);
                Check(changes == completed && journal.Progress(page) == page.requiredCount,
                    "Repeated completion: " + page.name);
                Check(other.Progress(page) == 0 && original == EditorJsonUtility.ToJson(page),
                    "Progress leaked to another player or asset: " + page.name);
            }

            Invoke(journal, "OnDisable");
            Invoke(journal, "OnEnable");
            Check(pages.All(journal.IsComplete), "Re-enabling the player lost progress");
            Invoke(journal, "OnDisable");
            Invoke(other, "OnDisable");
            Debug.Log($"JOURNAL_VALIDATION_OK: {checks} checks passed.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static bool HasText(params string[] values) => values.All(t => !string.IsNullOrWhiteSpace(t));

    private static PlayerJournal CreateJournal(GameObject prefab, Scene scene)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        var result = instance.GetComponent<PlayerJournal>();
        if (result == null) throw new InvalidOperationException("Missing PlayerJournal on the player prefab.");
        Invoke(result, "OnEnable");
        return result;
    }

    // Vòng đời MonoBehaviour không chạy tự động trong Edit Mode.
    private static void Invoke(PlayerJournal journal, string method) =>
        typeof(PlayerJournal).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(journal, null);

    private static void Perform(JournalEvents events, JournalQuest page)
    {
        switch (page)
        {
            case FarmQuest farm: events.Farm(farm.action, farm.item); break;
            case InteractionQuest talk: events.Interact(talk.target); break;
            case ExplorationQuest visit: events.Explore(visit.target); break;
            default: throw new InvalidOperationException("Unknown quest type: " + page.name);
        }
    }
}
