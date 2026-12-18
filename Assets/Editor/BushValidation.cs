using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Tool = PlayerToolController.ToolType;

public static class BushValidation
{
    [MenuItem("Tools/Living Farm/Validate Bushes")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run bush validation outside Play Mode.");

        var scene = EditorSceneManager.NewPreviewScene();
        var catalog = InventoryCatalog.Instance;
        try
        {
            GameObject Spawn(string path) => (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + path + ".prefab"), scene);
            var player = Spawn("Player");
            var tools = player.GetComponent<PlayerToolController>();
            var inventory = player.GetComponent<PlayerInventory>();
            var bushes = Enumerable.Range(1, 6).Select(i => Spawn($"Bush/Bush_{i}").GetComponent<BushController>())
                .ToArray();
            for (int i = 0; i < bushes.Length; ++i)
            {
                var bush = bushes[i];
                Check(bush.CanTakeHit && bush.GetComponent<Collider2D>().isTrigger, bush.name);
                var data = new SerializedObject(bush).FindProperty("data").objectReferenceValue;
                Check(data is BushData, "BushData: " + bush.name);
                var config = new SerializedObject(data);
                var seeds = config.FindProperty("seeds");
                string[] expected = i < 2 ? new[] { "seed_wheat", "seed_corn" } :
                    i < 4 ? new[] { "seed_strawberry", "seed_pumpkin" } : Array.Empty<string>();
                Check(seeds.arraySize == expected.Length, "Drop count: " + bush.name);
                if (expected.Length > 0)
                    Check(config.FindProperty("dropChance").floatValue > 0f, "Enabled drops: " + bush.name);
                foreach (var id in expected)
                {
                    var seed = catalog.GetItem(id);
                    Check(seed != null && catalog.GetCrop(seed) != null && Enumerable.Range(0, seeds.arraySize)
                        .Any(j => seeds.GetArrayElementAtIndex(j).objectReferenceValue == seed), id);
                }
            }

            var clean = FarmSnapshot.Capture(scene);
            var target = bushes[0];
            Action impact = null;
            bool Play(PlayerAnimationController.Anim _, Action act) { impact = act; return true; }
            int slot = Enumerable.Range(0, InventoryModel.HotbarSize)
                .First(i => inventory.Model[i].Item?.category == ItemCategory.Seed);
            inventory.SelectSlot(slot);
            Check(!BushHandler.Execute(target, tools, Play) && impact == null, "A seed cannot clear a bush");
            tools.SelectTool(Tool.Axe);
            Check(BushHandler.Execute(target, tools, Play), "Start swing");
            inventory.SelectSlot(slot);
            impact();
            Check(target.CanTakeHit, "Changing to a non-tool before contact cancels the hit");

            var actions = new[] { Tool.Hoe, Tool.WateringCan, Tool.Axe, Tool.Pickaxe, Tool.Hammer, Tool.Hoe };
            for (int i = 0; i < bushes.Length; ++i)
            {
                tools.SelectTool(actions[i]);
                Check(tools.CurrentTool == actions[i] && BushHandler.Execute(bushes[i], tools, Play) &&
                    bushes[i].CanTakeHit, "Wait for impact: " + actions[i]);
                impact();
                Check(!bushes[i].gameObject.activeSelf && !BushHandler.Execute(bushes[i], tools, Play),
                    "Clear exactly once: " + bushes[i].name);
            }
            var saved = JsonUtility.FromJson<FarmSnapshot>(JsonUtility.ToJson(FarmSnapshot.Capture(scene)));
            clean.Restore(scene, catalog);
            Check(bushes.All(b => b.CanTakeHit), "Restore intact bushes");
            saved.Restore(scene, catalog);
            Check(bushes.All(b => !b.gameObject.activeSelf), "Restore cleared bushes");
            Debug.Log("BUSH_VALIDATION_OK");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException("Bush: " + description);
    }
}
