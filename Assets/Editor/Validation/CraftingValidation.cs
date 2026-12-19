using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public static class CraftingValidation
{
    [MenuItem("Tools/Living Farm/Validate Crafting")]
    public static void Run()
    {
        var book = AssetDatabase.LoadAssetAtPath<CraftingBook>("Assets/Data/CraftingBook.asset");
        Check(book && book.recipes.Length > 0, "Missing recipe book");
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var home = player.GetComponent<PlayerHome>();
        Check(home && new SerializedObject(home).FindProperty("recipes").objectReferenceValue == book &&
            new SerializedObject(player.GetComponent<PlayerMenus>()).FindProperty("home").objectReferenceValue == home,
            "Player home and recipe bindings");
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Building/Starter_House.prefab")
            .GetComponentInChildren<HomeEntrance>(), "Starter house entrance");
        Check(Array.Exists(EditorBuildSettings.scenes, s => s.enabled && s.path == "Assets/Scenes/HomeInterior.unity"),
            "HomeInterior needs to be in the build");
        var ui = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/HomeInterior.uxml").CloneTree();
        foreach (string button in new[] { "open-craft", "workbench", "make", "recipe-previous", "recipe-next",
                     "craft-back", "open-sleep", "bed", "small-bed", "sleep-confirm", "sleep-back", "leave-home" })
            Check(ui.Q<Button>(button) != null, "Home button: " + button);
        foreach (var recipe in book.recipes)
        {
            var bag = new InventoryModel();
            foreach (var ingredient in recipe.ingredients)
                Check(bag.TryAddExact(ingredient.item, ingredient.count), "Invalid ingredient or capacity");
            var service = new CraftingService(bag, book);
            Check(service.Execute(recipe) == CraftingResult.Success &&
                bag.CountOf(recipe.output.item) == recipe.output.count, "Configured recipe must be craftable");
        }

        var temporary = ScriptableObject.CreateInstance<CraftingBook>();
        try
        {
            var catalog = InventoryCatalog.Instance;
            var wood = catalog.GetItem("wood");
            var stone = catalog.GetItem("stone");
            var plank = catalog.GetItem("plank");
            var recipe = new CraftingRecipe
            {
                ingredients = new[] { Amount(wood, 1), Amount(stone, 1), Amount(wood, 2) },
                output = Amount(plank, 1)
            };
            temporary.recipes = new[] { recipe };
            var bag = new InventoryModel();
            var service = new CraftingService(bag, temporary);
            bag.Add(wood, 2);
            bag.Add(stone, 2);
            Check(service.Execute(recipe) == CraftingResult.MissingIngredients && bag.CountOf(wood) == 2 &&
                bag.CountOf(stone) == 2, "Repeated ingredients require their total; no partial consumption");
            bag.Add(wood, 2);
            bag.Add(catalog.GetItem("hoe"), InventoryModel.Capacity - 2);
            Check(service.Execute(recipe) == CraftingResult.InventoryFull && bag.CountOf(wood) == 4 &&
                bag.CountOf(stone) == 2, "Full inventory leaves ingredients intact");
            bag.Take(0, 1);
            bag.LeftClick(1);
            Check(service.Execute(recipe) == CraftingResult.CursorBusy && bag.ReturnCursor(), "Protect cursor");
            Check(service.Execute(new CraftingRecipe()) == CraftingResult.InvalidRecipe, "Reject foreign recipes");
            recipe.output = Amount(plank, 0);
            Check(service.Execute(recipe) == CraftingResult.InvalidRecipe, "Reject zero output");
            recipe.output = Amount(plank, 1);
            int changes = 0;
            bag.Changed += () =>
            {
                changes++;
                Check(service.Execute(recipe) == CraftingResult.Busy, "Reject reentrant craft");
                Check(bag.CountOf(wood) == 0 && bag.CountOf(stone) == 1 && bag.CountOf(plank) == 1,
                    "Observers see only the final state");
            };
            Check(service.Evaluate(recipe) == CraftingResult.Success && changes == 0 && bag.CountOf(wood) == 3,
                "Preview is read-only and recognizes a slot freed by an ingredient");
            Check(service.Execute(recipe) == CraftingResult.Success && changes == 1, "Commit exactly once");
            Debug.Log("CRAFTING_VALIDATION_OK");
        }
        finally { UnityEngine.Object.DestroyImmediate(temporary); }
    }

    private static CraftingAmount Amount(ItemData item, int count) => new() { item = item, count = count };

    private static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException("Crafting: " + description);
    }
}
