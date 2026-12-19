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
        BushData testData = null;
        try
        {
            GameObject Spawn(string path) => (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + path + ".prefab"), scene);
            var player = Spawn("Player");
            var tools = player.GetComponent<PlayerToolController>();
            var interaction = new SerializedObject(player.GetComponent<PlayerInteraction>());
            var toolConfig = (InteractionConfig)interaction.FindProperty("config").objectReferenceValue;
            var inventory = player.GetComponent<PlayerInventory>();
            var bushes = Enumerable.Range(1, 6).Select(i => Spawn($"Bush/Bush_{i}").GetComponent<BushController>())
                .ToArray();
            var maxHealth = new int[bushes.Length];
            for (int i = 0; i < bushes.Length; ++i)
            {
                var bush = bushes[i];
                Check(bush.CanTakeHit && bush.GetComponent<Collider2D>().isTrigger, bush.name);
                var owner = new SerializedObject(bush);
                var reference = owner.FindProperty("data");
                Check(reference.objectReferenceValue is BushData, "BushData: " + bush.name);
                if (i == 0)
                {
                    // Thử bụi nhiều máu trên bản sao, không sửa asset dùng chung.
                    testData = UnityEngine.Object.Instantiate((BushData)reference.objectReferenceValue);
                    var settings = new SerializedObject(testData);
                    settings.FindProperty("maxHealth").intValue = 2;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    reference.objectReferenceValue = testData;
                    owner.ApplyModifiedPropertiesWithoutUndo();
                }
                var config = new SerializedObject(reference.objectReferenceValue);
                maxHealth[i] = config.FindProperty("maxHealth").intValue;
                Check(maxHealth[i] > 0 && config.FindProperty("dropCount").intValue > 0 &&
                    config.FindProperty("pickupDelay").floatValue >= 0f, "Bush tuning: " + bush.name);
                var seeds = config.FindProperty("seeds");
                string[] expected = i < 2 ? new[] { "seed_wheat", "seed_corn" } :
                    i < 4 ? new[] { "seed_strawberry", "seed_pumpkin" } : Array.Empty<string>();
                Check(seeds.arraySize == expected.Length, "Drop count: " + bush.name);
                float chance = config.FindProperty("dropChance").floatValue;
                Check(expected.Length > 0 ? chance > 0f && chance < 1f : chance == 0f,
                    "Seed drop chance: " + bush.name);
                foreach (var id in expected)
                {
                    var seed = catalog.GetItem(id);
                    Check(seed != null && catalog.GetCrop(seed) != null && Enumerable.Range(0, seeds.arraySize)
                        .Any(j => seeds.GetArrayElementAtIndex(j).objectReferenceValue == seed), id);
                }
            }

            var clean = FarmSnapshot.Capture(scene);
            var target = bushes[0];
            Func<bool> impact = null;
            bool Play(PlayerAnimationController.Anim _, Func<bool> act) { impact = act; return true; }
            int slot = Enumerable.Range(0, InventoryModel.HotbarSize)
                .First(i => inventory.Model[i].Item?.category == ItemCategory.Seed);
            inventory.SelectSlot(slot);
            Check(!BushHandler.Execute(target, tools, toolConfig, Play) && impact == null, "A seed cannot clear a bush");
            tools.SelectTool(Tool.Axe);
            Check(BushHandler.Execute(target, tools, toolConfig, Play), "Start swing");
            inventory.SelectSlot(slot);
            Check(!impact() && target.CanTakeHit, "Changing to a non-tool before contact cancels the hit");

            var actions = new[] { Tool.Hoe, Tool.WateringCan, Tool.Axe, Tool.Pickaxe, Tool.Hammer, Tool.Hoe };
            for (int i = 0; i < bushes.Length; ++i)
            {
                if (maxHealth[i] > 1)
                {
                    bushes[i].ApplyHit(maxHealth[i] - 1);
                    Check(bushes[i].CanTakeHit, "Survive a partial hit");
                    var partial = JsonUtility.FromJson<FarmSnapshot>(JsonUtility.ToJson(FarmSnapshot.Capture(scene)));
                    bushes[i].ApplyHit(1);
                    Check(!bushes[i].CanTakeHit, "One remaining hit clears the bush");
                    partial.Restore(scene, catalog);
                    Check(bushes[i].CanTakeHit, "Restore one remaining hit");
                }
                tools.SelectTool(actions[i]);
                Check(tools.CurrentTool == actions[i] && BushHandler.Execute(bushes[i], tools, toolConfig, Play) &&
                    bushes[i].CanTakeHit, "Wait for impact: " + actions[i]);
                Check(impact() && !impact() && !bushes[i].gameObject.activeSelf &&
                    !BushHandler.Execute(bushes[i], tools, toolConfig, Play),
                    "Clear exactly once: " + bushes[i].name);
            }
            var saved = JsonUtility.FromJson<FarmSnapshot>(JsonUtility.ToJson(FarmSnapshot.Capture(scene)));
            clean.Restore(scene, catalog);
            Check(bushes.All(b => b.CanTakeHit), "Restore intact bushes");
            saved.Restore(scene, catalog);
            Check(bushes.All(b => !b.gameObject.activeSelf), "Restore cleared bushes");
            Debug.Log("BUSH_VALIDATION_OK");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            if (testData != null) UnityEngine.Object.DestroyImmediate(testData);
        }
    }

    private static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException("Bush: " + description);
    }
}
