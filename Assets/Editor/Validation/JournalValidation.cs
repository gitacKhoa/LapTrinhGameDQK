using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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
            var wallet = journal.GetComponent<PlayerWallet>();
            var otherWallet = other.GetComponent<PlayerWallet>();
            long expectedGold = wallet.Balance;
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
            var lines = pages.GroupBy(p => p.Line).ToArray();
            Check(lines.Length == 4 && lines.All(l => journal.IsUnlocked(l.First())),
                "Each of the four independent lines begins unlocked");
            Check(pages.OfType<HusbandryQuest>().Select(p => p.Action).SequenceEqual(new[]
                { HusbandryAction.Repair, HusbandryAction.Capture, HusbandryAction.Collect }),
                "Repair the pen, capture an animal, then collect produce");
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/FarmHUD.uxml").CloneTree();
            foreach (var button in new[] { "line-farming", "line-interaction", "line-exploration", "line-husbandry" })
                Check(tree.Q<Button>(button)?.Q<Label>(className: "line-count") != null, button);
            Check(tree.Q("lock-mark") != null, "Locked page indicator");
            Check(tree.Q<Label>("quest-reward") != null && tree.Q<Label>("reward-message") != null,
                "Gold reward labels");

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

            Check(pages.Length >= 30 && pages.Where(q => q.Line == JournalLine.Exploration).All(journal.IsUnlocked),
                "All exploration destinations must be available from the start");
            foreach (var locked in lines.Where(line => line.Key != JournalLine.Exploration).SelectMany(line => line.Skip(1)))
            {
                Perform(journal.Events, locked);
                Check(changes == 0 && !journal.IsUnlocked(locked) && journal.Progress(locked) == 0,
                    "No early progress for " + locked.name);
            }

            // Đảo thứ tự tuyến nhưng giữ thứ tự nhiệm vụ trong từng tuyến.
            Check(wallet.Balance == expectedGold, "Locked or invalid actions must not pay");
            foreach (var page in lines.Reverse().SelectMany(line => line.Key == JournalLine.Exploration ? line.Reverse() : line.AsEnumerable()))
            {
                Check(page.GoldReward > 0, "Missing gold reward: " + page.name);
                var original = EditorJsonUtility.ToJson(page);
                Check(journal.IsUnlocked(page) && journal.Progress(page) == 0 && !journal.IsComplete(page),
                    "Unexpected lock or progress: " + page.name);
                for (int i = 0; i < page.requiredCount; i++)
                {
                    int before = changes;
                    Perform(journal.Events, page);
                    if (i + 1 == page.requiredCount) expectedGold += page.GoldReward;
                    Check(wallet.Balance == expectedGold, "Pay only at completion: " + page.name);
                    Check(changes == before + 1 && journal.Progress(page) == i + 1 &&
                        journal.IsComplete(page) == (i + 1 == page.requiredCount), "Progress: " + page.name);
                }

                int completed = changes;
                Perform(journal.Events, page);
                Check(wallet.Balance == expectedGold, "No duplicate reward: " + page.name);
                Check(changes == completed && journal.Progress(page) == page.requiredCount,
                    "Repeated completion: " + page.name);
                Check(other.Progress(page) == 0 && original == EditorJsonUtility.ToJson(page),
                    "Progress leaked to another player or asset: " + page.name);
            }

            Invoke(journal, "OnDisable");
            Invoke(journal, "OnEnable");
            Check(pages.All(journal.IsComplete), "Re-enabling the player lost progress");

            var inventory = other.GetComponent<PlayerInventory>();
            var saved = PlayerSnapshot.Capture(journal.GetComponent<PlayerInventory>(), wallet, journal);
            var catalog = InventoryCatalog.Instance;
            saved.Restore(catalog, inventory, otherWallet, other);
            Check(pages.All(other.IsComplete), "Restore all four lines by ID");
            foreach (var page in pages) Perform(other.Events, page);
            Check(otherWallet.Balance == expectedGold, "Restore and replay do not pay again");

            saved.quests = saved.quests.Take(saved.quests.Length - 1).ToArray();
            Check(!saved.IsValid(catalog, other), "A partially missing line is not a legacy save");
            saved.journalRevision = 0;
            var oldPages = pages.Where(q => !q.addedInExpansion && q.Line != JournalLine.Husbandry).Reverse();
            var first = pages.OfType<FarmQuest>().First();
            var second = pages.OfType<FarmQuest>().Skip(1).First();
            saved.quests = oldPages.Select(q => new PlayerSnapshot.Quest
                { id = q.saveId, progress = q == second ? q.requiredCount : 0 }).ToArray();
            saved.Restore(catalog, inventory, otherWallet, other);
            Check(pages.OfType<HusbandryQuest>().All(q => other.Progress(q) == 0) &&
                !other.IsUnlocked(second) && !other.IsComplete(second) && other.Progress(second) == second.requiredCount,
                "Legacy progress kept behind earlier pages without granting husbandry progress");
            for (int i = 0; i < first.requiredCount; ++i) Perform(other.Events, first);
            Check(other.IsComplete(second), "Legacy credit reappears after completing prerequisites");
            Check(otherWallet.Balance == expectedGold + first.GoldReward, "Only the new completion pays");
            saved.quests = saved.quests.Skip(1).ToArray();
            Check(!saved.IsValid(catalog, other), "Reject a missing legacy quest");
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
        typeof(PlayerWallet).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(instance.GetComponent<PlayerWallet>(), null);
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
            case HusbandryQuest animal: events.Husbandry(animal.Action); break;
            default: throw new InvalidOperationException("Unknown quest type: " + page.name);
        }
    }
}
