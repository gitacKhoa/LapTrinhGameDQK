using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run from the menu or with -executeMethod InventoryValidation.Run. No scene or asset edits.
public static class InventoryValidation
{
    private const int Bag = InventoryModel.HotbarSize;
    private const int Capacity = InventoryModel.Capacity;
    private static int checks;

    [MenuItem("Tools/Living Farm/Validate Inventory")]
    public static void Run()
    {
        checks = 0;
        var carrot = Load("carrot");
        var seed = Load("seed_carrot");
        var wood = Load("wood");
        var hoe = Load("hoe");
        int max = carrot.maxStack;
        Check(Bag == 9 && Capacity == 36, "Nine hotbar slots and three backpack rows");

        var model = new InventoryModel();
        int changes = 0;
        model.Changed += () => changes++;
        Check(model.Add(carrot, max + 5) == 0 && changes > 0, "Pickup notifies observers");
        Check(Is(model[0], carrot, max) && Is(model[1], carrot, 5), "Pickup fills hotbar left to right");
        model.QuickMove(1);
        Check(model[1].IsEmpty && Is(model[Bag], carrot, 5), "Shift to backpack");
        model.Add(carrot, max);
        Check(Is(model[Bag], carrot, max) && Is(model[1], carrot, 5),
            "Merge in backpack before opening a new hotbar stack");
        model.Take(0, 2);
        model.LeftClick(1);
        model.LeftClick(0);
        Check(Is(model[0], carrot, max) && Is(model.Cursor, carrot, 3), "Partial merge keeps excess on cursor");
        Check(model.ReturnCursor() && Is(model[1], carrot, 3), "Close returns leftovers to original slot");

        model = new InventoryModel();
        model.Add(carrot, 9);
        model.Add(hoe, 2);
        Check(Is(model[1], hoe, 1) && Is(model[2], hoe, 1), "Tools do not stack");
        model.RightClick(0);
        Check(Is(model[0], carrot, 4) && Is(model.Cursor, carrot, 5), "Split rounds up on cursor");
        model.RightClick(Bag);
        model.RightClick(Bag);
        Check(Is(model[Bag], carrot, 2) && Is(model.Cursor, carrot, 3), "Right click places one at a time");
        Check(Is(model.TakeCursor(1), carrot, 1) && model.ReturnCursor() && Is(model[0], carrot, 6),
            "Drop one, then close while holding the rest");
        model.LeftClick(2);
        model.LeftClick(Bag);
        Check(Is(model[Bag], hoe, 1) && Is(model.Cursor, carrot, 2), "Unlike stacks swap");
        Check(model.ReturnCursor() && model.Cursor.IsEmpty && Total(model, carrot) == 8 && Total(model, hoe) == 2,
            "Closing after swap conserves both item types");

        model = new InventoryModel();
        model.Add(carrot, max - 2);
        model.Add(hoe, Bag - 1);
        model.Add(carrot, 9);
        Check(Is(model.Take(0, 3), carrot, 3), "Remove from selected stack");
        model.QuickMove(Bag);
        Check(Is(model[0], carrot, max) && Is(model[Bag], carrot, 4), "Partial shift keeps excess at source");
        model.Add(hoe, Capacity - Bag - 1);
        Check(model.Add(carrot, max) == 4 && Is(model[Bag], carrot, max), "Full bag accepts only available space");
        Check(model.Add(wood, 10) == 10, "Rejected pickup stays on ground");
        model.QuickMove(Bag);
        Check(Total(model, carrot) == 2 * max && Total(model, hoe) == Capacity - 2, "Blocked shift loses nothing");
        model.RightClick(0);
        model.LeftClick(1);
        Check(!model.ReturnCursor() && Is(model.Cursor, hoe, 1) && Total(model, carrot) == 2 * max,
            "A full bag retains the displaced tool on the cursor instead of discarding it");
        model.LeftClick(1);
        Check(model.ReturnCursor() && Is(model[0], carrot, max) && Is(model[1], hoe, 1), "Undo split and swap");

        model = new InventoryModel();
        model.Add(hoe, Bag);
        model.Add(wood, 25);
        model.Add(carrot, 8);
        model.Add(seed, 3);
        model.RightClick(Bag);
        model.LeftClick(Capacity - 1);
        model.Take(0, 1);
        model.SortBackpack();
        Check(model[0].IsEmpty && Is(model[Bag - 1], hoe, 1), "Sort leaves hotbar intact, even with a gap");
        Check(Is(model[Bag], seed, 3) && Is(model[Bag + 1], carrot, 8) && Is(model[Bag + 2], wood, 25)
            && Total(model, wood) == 25 && model[Capacity - 1].IsEmpty, "Sort compacts and merges by category");

        model = new InventoryModel(2, 1);
        Check(model.Add(carrot, max * 3 + 1) == 1 && !model.CanAdd(wood, 1) && model[2].IsEmpty &&
            Is(model[Bag], carrot, max), "Reduced bag keeps backpack indices and rejects overflow");
        model.LeftClick(0);
        model.LeftClick(2);
        model.RightClick(Bag + 1);
        Check(model.Cursor.Count == max && model.ReturnCursor(), "Cannot put held items into hidden slots");
        model = new InventoryModel(1, 0);
        model.Add(wood, 1);
        model.QuickMove(0);
        model.SortBackpack();
        Check(Is(model[0], wood, 1) && !model.TryAddExact(carrot, 1), "No backpack does not invent space");
        ValidateIntegration();
        Debug.Log($"INVENTORY_VALIDATION_OK: {checks} checks passed.");
    }

    private static void ValidateIntegration()
    {
        var catalog = InventoryCatalog.Instance;
        Check(catalog != null && catalog.font != null && catalog.dropShadow != null, "Catalog, font and shadow");
        Check(catalog.panel && catalog.slot && catalog.selectedSlot && catalog.bag && catalog.plate &&
              catalog.sortButton && catalog.sortDisabled && catalog.sortHover && catalog.bagButton &&
              catalog.bagHover && catalog.close && catalog.keycap && catalog.coin && catalog.divider, "UI references");
        var ids = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Data/Items" });
        Check(ids.Length == catalog.items.Length && catalog.items.All(i => i && i.icon && catalog.GetItem(i.id) == i),
            "Every item has a distinct id, an icon and a runtime reference");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var bag = player.GetComponent<PlayerInventory>();
            var tools = player.GetComponent<PlayerToolController>();
            Check(tools.CurrentTool == PlayerToolController.ToolType.Hoe, "Player starts with hoe");
            int last = bag.Model.HotbarCount - 1;
            bag.Cycle(-1);
            Check(bag.SelectedSlot == last && tools.CurrentTool == catalog.GetTool(bag.SelectedStack.Item),
                "Backward wrap uses the last visible slot");
            bag.Cycle(1);
            bag.Model.LeftClick(0);
            Check(tools.CurrentTool == PlayerToolController.ToolType.None, "Moving tool clears selected action");
            bag.Model.LeftClick(last);
            bag.Model.ReturnCursor();
            bag.SelectSlot(last);
            Check(tools.CurrentTool == PlayerToolController.ToolType.Hoe, "Tool follows slot contents");

            var wood = catalog.GetItem("wood");
            var drop = WorldItem.Spawn(wood, 6, Vector3.zero, scene, 0f);
            for (int i = 0; i < Capacity; i++) bag.Model.Take(i, int.MaxValue);
            bag.Add(wood, wood.maxStack * bag.Model.UsableCapacity - 2);
            Check(drop.TryCollect(bag) == 2 && drop.Count == 4, "Ground stack retains pickup overflow");
            bag.Model.Take(0, 4);
            Check(drop.TryCollect(bag) == 4 && !drop.gameObject.activeSelf && drop.TryCollect(bag) == 0,
                "Collect remainder once after making room");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static ItemData Load(string id)
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/Data/Items/Item_{id}.asset");
        Check(item != null && item.id == id && item.icon != null, $"Item and icon resolve: {id}");
        return item;
    }

    private static int Total(InventoryModel model, ItemData item)
    {
        int total = model.Cursor.Item == item ? model.Cursor.Count : 0;
        for (int i = 0; i < Capacity; i++)
            if (model[i].Item == item) total += model[i].Count;
        return total;
    }

    private static bool Is(ItemStack stack, ItemData item, int count) => stack.Item == item && stack.Count == count;

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Inventory: " + description);
        checks++;
    }
}
