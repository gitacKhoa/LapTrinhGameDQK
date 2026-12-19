using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class SaveValidation
{
    [MenuItem("Tools/Living Farm/Validate Save")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run save validation outside Play Mode.");

        var scene = EditorSceneManager.NewPreviewScene();
        string folder = Path.Combine(Application.temporaryCachePath, "FarmTest-" + Guid.NewGuid().ToString("N"));
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Check(!prefab.GetComponent<GameSession>() && !prefab.GetComponent<PlayerMenus>() &&
                !prefab.GetComponent<UIDocument>(), "Session and UI belong to the scene");
            var ui = CheckSceneBindings().CloneTree();
            foreach (string button in new[] { "new-farm", "continue-farm", "title-options", "quit", "begin",
                         "replace-save", "keep-save", "save", "return-title", "resume", "pause-open", "apply-options" })
                Check(ui.Q<Button>(button) != null, button);
            Check(ui.Q<TextField>("player-name").maxLength == GameSnapshot.NameLimit &&
                  ui.Q<TextField>("farm-name").maxLength == GameSnapshot.NameLimit, "Profile inputs");
            Check(!GameSnapshot.ValidName("  ") && !GameSnapshot.ValidName("<b>A</b>") &&
                  !GameSnapshot.ValidName(new string('a', 25)), "Invalid names");

            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var inventory = player.GetComponent<PlayerInventory>();
            var wallet = player.GetComponent<PlayerWallet>();
            var journal = player.GetComponent<PlayerJournal>();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(PlayerWallet).GetMethod("Awake", flags).Invoke(wallet, null);
            typeof(PlayerJournal).GetMethod("OnEnable", flags).Invoke(journal, null);
            var catalog = InventoryCatalog.Instance;
            var quest = journal.Definition.quests.Single(q => q.saveId == "till");
            var first = inventory.Model[0];
            inventory.Model.LeftClick(0);
            inventory.Model.LeftClick(8);
            inventory.SelectSlot(8);
            journal.Events.Farm(FarmAction.Till);
            Check(wallet.TryCredit(7), "Wallet credit");
            long savedBalance = wallet.Balance;
            WorldItem.Spawn(catalog.rockDrop, 2, Vector3.left, scene, 1f);
            var data = new GameSnapshot
            {
                version = GameSnapshot.CurrentVersion, scene = "Test", playerName = "An", farmName = "Vườn Mộc",
                position = Vector3.left, facing = Vector2.up, health = 75, stamina = 80,
                day = 2, hour = 13, minute = 47, minuteProgress = 0.25f,
                weather = Core.WeatherType.Rainy,
                player = PlayerSnapshot.Capture(inventory, wallet, journal), farm = FarmSnapshot.Capture(scene)
            };
            bool Valid(GameSnapshot s) => s.ValidHeader("Test", 100, 100) &&
                s.player.IsValid(catalog, journal) && s.farm.IsValid(scene, catalog);
            var path = Path.Combine(folder, "test.json");
            var store = new GameSaveStore(path);
            Check(!store.Exists && store.Read(Valid, out _) == null, "Fresh install");
            store.Write(data);
            data.day++;
            store.Write(data);
            var loaded = store.Read(Valid, out bool backup);
            Check(!backup && loaded != null && loaded.day == 3 && loaded.minuteProgress == 0.25f &&
                  loaded.weather == Core.WeatherType.Rainy &&
                  loaded.farmName == "Vườn Mộc" && loaded.position == Vector3.left, "Round-trip");
            Check(!loaded.ValidHeader("Other", 100, 100), "Wrong map");
            loaded.player.slots[8].itemId = "unknown";
            Check(!Valid(loaded), "Unknown item");
            loaded.player.slots[8].itemId = first.Item.id;
            loaded.player.balance = -1;
            Check(!Valid(loaded), "Negative wallet");
            File.WriteAllText(path, "{");
            loaded = store.Read(Valid, out backup);
            Check(backup && loaded != null && loaded.day == 2, "Recover previous save");

            inventory.Model.Take(8, 1);
            inventory.SelectSlot(0);
            journal.Events.Farm(FarmAction.Till);
            wallet.TrySpend(3);
            WorldItem.Spawn(catalog.treeDrop, 3, Vector3.right, scene);
            loaded.player.Restore(catalog, inventory, wallet, journal);
            loaded.farm.Restore(scene, catalog);
            Check(wallet.Balance == savedBalance && inventory.SelectedSlot == 8 && inventory.Model[0].IsEmpty &&
                  inventory.SelectedStack.Item == first.Item && journal.Progress(quest) == 1, "Player restoration");
            Check(!journal.HasWatchedGrandpaCutscene &&
                  !JsonUtility.FromJson<PlayerSnapshot>("{\"balance\":1}").hasWatchedGrandpaCutscene,
                "Old saves have not received the village gift");
            var completed = PlayerSnapshot.Capture(inventory, wallet, journal);
            completed.quests = journal.Definition.quests.Select(q =>
                new PlayerSnapshot.Quest { id = q.saveId, progress = q.requiredCount }).ToArray();
            completed.toolUpgrades = 7;
            completed.hasWatchedGrandpaCutscene = true;
            completed.Restore(catalog, inventory, wallet, journal);
            Check(PlayerSnapshot.Capture(inventory, wallet, journal).toolUpgrades == completed.toolUpgrades, "Restore all tool upgrades");
            Check(journal.HasWatchedGrandpaCutscene &&
                PlayerSnapshot.Capture(inventory, wallet, journal).hasWatchedGrandpaCutscene, "Village gift round-trip");
            loaded.player.Restore(catalog, inventory, wallet, journal);
            Check(!journal.HasWatchedGrandpaCutscene, "Gift state belongs to the restored farm");
            var drop = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<WorldItem>()).Single();
            Check(drop.Item == catalog.rockDrop && drop.Count == 2 && drop.transform.position == Vector3.left,
                "Replace drops without duplication");
            store.Write(loaded);
            File.WriteAllText(path, "{}");
            Check(store.Read(Valid, out backup) != null && backup, "Preserve valid fallback");
            File.WriteAllText(path + ".bak", "{}");
            Check(store.Read(Valid, out _) == null && wallet.Balance == savedBalance, "Reject both corrupt files");
            Debug.Log("SAVE_VALIDATION_OK");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    private static VisualTreeAsset CheckSceneBindings()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Start_Base.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var rain = new SerializedObject(roots.SelectMany(r => r.GetComponentsInChildren<RainEffects>()).Single());
            foreach (var field in new[] { "drop", "particleMaterial", "ambience" })
                Check(rain.FindProperty(field).objectReferenceValue != null, "Rain reference " + field);
            var player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerController>()).Single();
            var session = roots.SelectMany(r => r.GetComponentsInChildren<GameSession>()).Single();
            var menus = roots.SelectMany(r => r.GetComponentsInChildren<PlayerMenus>()).Single();
            var document = menus.GetComponent<UIDocument>();
            var menu = new SerializedObject(menus);
            var inventory = new SerializedObject(player.GetComponent<PlayerInventory>());
            Check(new SerializedObject(session).FindProperty("player").objectReferenceValue == player &&
                menu.FindProperty("session").objectReferenceValue == session, "Session binding");
            Check(document && document.panelSettings &&
                document.visualTreeAsset == AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/FarmHUD.uxml") &&
                menu.FindProperty("document").objectReferenceValue == document &&
                inventory.FindProperty("document").objectReferenceValue == document &&
                inventory.FindProperty("menus").objectReferenceValue == menus, "Inventory and menus share the HUD");
            foreach (var field in new[] { "trade", "journal", "wallet", "inventory", "animations", "home" })
                Check(menu.FindProperty(field).objectReferenceValue is Component component &&
                    component.gameObject == player.gameObject, "Menu reference: " + field);
            Check(menu.FindProperty("copy").objectReferenceValue, "Menu text");
            return document.visualTreeAsset;
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException("Save: " + description);
    }
}
