using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// Chạy trong Preview Scene, không ghi lại prefab/asset hay chỉnh scene đang mở.
public static class TradeValidation
{
    private static int checks;

    [MenuItem("Tools/Living Farm/Validate Trade")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run trade validation outside Play Mode.");
        checks = 0;
        var registry = InventoryCatalog.Instance;
        Check(registry && registry.shops != null && registry.shops.Length > 0, "Shop registry");
        var shops = registry.shops;
        foreach (var shop in shops)
        {
            Check(shop && !string.IsNullOrWhiteSpace(shop.displayName) &&
                !string.IsNullOrWhiteSpace(shop.greeting) && shop.offers.Length > 0, "Shop text and offers");
            Check(shop.offers.All(o => o != null && o.item && registry.items.Contains(o.item) && o.UnitPrice > 0),
                "Registered items and positive prices: " + shop.name);
            Check(shop.offers.GroupBy(o => (o.direction, o.item)).All(group => group.Count() == 1),
                "No duplicate offers: " + shop.name);
        }

        var seedShop = shops.Single(s => s.offers.Any(o => o.item.category == ItemCategory.Seed));
        var foodShop = shops.Single(s => s.offers.Any(o =>
            o.direction == TradeDirection.Sell && o.item.category == ItemCategory.Crop));
        var livestock = shops.Single(s => s.OffersPenRepair);
        var wheat = registry.GetItem("wheat");
        Check(livestock.offers.Any(o => o.direction == TradeDirection.Buy && o.item == wheat &&
            o.UnitPrice > wheat.sellPrice), "Livestock vendor sells wheat without resale arbitrage");
        foreach (string id in new[] { "egg", "milk", "wool" })
            Check(livestock.offers.Any(o => o.direction == TradeDirection.Sell &&
                o.item == registry.GetItem(id) && o.UnitPrice == o.item.sellPrice), "Animal product: " + id);
        var buy = seedShop.offers.First();
        var sell = foodShop.offers.First(o => o.direction == TradeDirection.Sell);
        Check(seedShop.offers.All(o => o.direction == TradeDirection.Buy && registry.GetCrop(o.item)) &&
            registry.crops.Count(c => !seedShop.offers.Any(o => o.item == c.seedItem)) == 2, "Two seeds reserved");
        Check(registry.crops.All(c => foodShop.offers.Any(o =>
            o.direction == TradeDirection.Sell && o.item == c.harvestItem)), "All crop harvests accepted");
        Check(foodShop.offers.Any(o => o.direction == TradeDirection.Buy && o.item.category == ItemCategory.Processed)
            && foodShop.offers.Any(o => o.direction == TradeDirection.Sell && o.item.category == ItemCategory.Resource),
            "Food and resources");
        Check(shops.Any(s => s.offers.Any(o =>
            o.direction == TradeDirection.Buy && o.item.category == ItemCategory.Fertilizer)), "Farm supplies");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            CheckBindings(prefab, shops);
            CheckSchedules(scene);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var startingBag = player.GetComponent<PlayerInventory>().Model;
            Check(registry.crops.Where(c => !seedShop.offers.Any(o => o.item == c.seedItem))
                .All(c => startingBag.CountOf(c.seedItem) == 0), "No reserved seeds in starter inventory");
            var wallet = player.GetComponent<PlayerWallet>();
            Check(wallet, "Wallet on player");
            var config = new SerializedObject(wallet).FindProperty("config").objectReferenceValue as WalletConfig;
            Check(config && config.startingBalance >= 0, "Wallet config");
            typeof(PlayerWallet).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(wallet, null);
            long starting = config.startingBalance;
            Check(wallet.Balance == starting, "Balance initialized from asset");
            Check(!wallet.TrySpend(long.MinValue) && !wallet.TryCredit(-1) && !wallet.TrySpend(0)
                && !wallet.TryCredit(0) && wallet.Balance == starting, "Reject non-positive amounts");
            if (starting > 0) wallet.TrySpend(starting);

            var bag = new InventoryModel();
            var service = new TradeService(wallet, bag);
            Check(!wallet.TrySpend(1) && service.Execute(seedShop, buy, 1) == TradeResult.InsufficientFunds &&
                bag.CountOf(buy.item) == 0 && wallet.Balance == 0, "No overdraft");
            Check(service.Execute(foodShop, buy, 1) == TradeResult.InvalidOffer &&
                service.Execute(seedShop, new TradeOffer { item = buy.item }, 1) == TradeResult.InvalidOffer,
                "Reject foreign or forged offers");
            Check(service.Execute(seedShop, buy, 0) == TradeResult.InvalidQuantity &&
                service.Execute(seedShop, buy, int.MinValue) == TradeResult.InvalidQuantity, "Invalid quantities");

            int count = buy.item.maxStack + 1;
            long total = (long)count * buy.UnitPrice;
            Check(wallet.TryCredit(total * 2) && wallet.CanAfford(total), "Fund wallet");
            int bagChanges = 0, walletChanges = 0;
            void ObserveBag()
            {
                bagChanges++;
                Check(wallet.Balance == total && bag.CountOf(buy.item) == count, "Bag sees committed wallet");
                Check(service.Execute(seedShop, buy, 1) == TradeResult.Busy, "No reentrant transaction");
            }
            void ObserveWallet()
            {
                walletChanges++;
                Check(wallet.Balance == total && bag.CountOf(buy.item) == count, "Wallet sees committed bag");
            }
            bag.Changed += ObserveBag;
            wallet.Changed += ObserveWallet;
            Check(service.Evaluate(seedShop, buy, count) == TradeResult.Success &&
                bagChanges == 0 && walletChanges == 0, "Preview is read-only");
            Check(service.Execute(seedShop, buy, count) == TradeResult.Success &&
                bagChanges == 1 && walletChanges == 1, "One signal per model for a multi-stack purchase");
            bag.Changed -= ObserveBag;
            wallet.Changed -= ObserveWallet;

            bag.LeftClick(0);
            Check(service.Execute(seedShop, buy, 1) == TradeResult.CursorBusy &&
                service.Execute(foodShop, sell, 1) == TradeResult.CursorBusy && bag.ReturnCursor(), "Protect cursor");
            int fill = buy.item.maxStack * InventoryModel.Capacity - count - 1;
            Check(bag.Add(buy.item, fill) == 0 && service.Execute(seedShop, buy, 2) == TradeResult.InventoryFull &&
                bag.CountOf(buy.item) == count + fill && wallet.Balance == total, "Never charge for partial purchase");
            Check(service.Execute(seedShop, buy, 1) == TradeResult.Success, "Use final stack space");

            bag = new InventoryModel();
            service = new TradeService(wallet, bag);
            count = sell.item.maxStack + 1;
            bag.Add(sell.item, count);
            long before = wallet.Balance;
            Check(service.Execute(foodShop, sell, count + 1) == TradeResult.NotEnoughItems &&
                bag.CountOf(sell.item) == count && wallet.Balance == before, "No partial sale");
            Check(service.Execute(foodShop, sell, count) == TradeResult.Success && bag.CountOf(sell.item) == 0 &&
                wallet.Balance == before + (long)sell.UnitPrice * count, "Sell across multiple stacks");
            Check(service.Execute(foodShop, sell, count) == TradeResult.NotEnoughItems, "Cannot sell twice");

            wallet.TryCredit(long.MaxValue - wallet.Balance);
            bag.Add(sell.item, 1);
            Check(!wallet.TryCredit(1) && service.Execute(foodShop, sell, 1) == TradeResult.BalanceOverflow &&
                bag.CountOf(sell.item) == 1 && wallet.Balance == long.MaxValue, "Reject overflow without item loss");
            Check(service.Execute(seedShop, buy, int.MaxValue) == TradeResult.InventoryFull &&
                wallet.Balance == long.MaxValue, "Large quantity does not wrap");
            Check(config.startingBalance == starting, "Asset stays unchanged");
            Debug.Log($"TRADE_VALIDATION_OK: {checks} checks passed.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void CheckSchedules(UnityEngine.SceneManagement.Scene scene)
    {
        var refresh = typeof(NpcSchedule).GetMethod("Refresh", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int id = 1; id <= 6; id++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/npc_{id}.prefab");
            var npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var schedule = npc.GetComponent<NpcSchedule>();
            Check(schedule && schedule.enabled, "Schedule on " + npc.name);
            void Hour(int hour) => refresh.Invoke(schedule, new object[] { hour });
            var scheduleSettings = new SerializedObject(schedule);
            int open = scheduleSettings.FindProperty("appearHour").intValue;
            int close = scheduleSettings.FindProperty("leaveHour").intValue;
            Hour(close - 1);
            Check(npc.activeSelf, "Available before night");
            if (close < 24)
            {
                Hour(close);
                Check(!npc.activeSelf && !npc.GetComponent<Collider2D>().isActiveAndEnabled, "No overnight collision");
            }
            if (open > 0)
            {
                Hour(open - 1);
                Check(!npc.activeSelf, "Hidden before dawn");
            }
            Hour(open);
            Check(npc.activeSelf && npc.GetComponent<NPCWander>().isActiveAndEnabled, "Returns at dawn");
        }
        var cow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/animal_cow_eat_down_00.prefab");
        Check(!cow.GetComponent<NpcSchedule>(), "Farm animals do not follow vendor hours");
    }

    private static void CheckBindings(GameObject prefab, ShopDefinition[] shops)
    {
        var document = prefab.GetComponent<UIDocument>();
        Check(document && document.panelSettings && document.visualTreeAsset, "Player UI document");
        var screen = document.visualTreeAsset.CloneTree().Q("trade-screen");
        Check(screen.Q<Button>("repair-tab").ClassListContains("is-hidden") &&
            screen.Q<Button>("repair-confirm") != null && screen.Q<Label>("repair-price") != null &&
            screen.Q<Label>("repair-status") != null, "Repair option hidden until a supporting vendor opens");
        var menus = new SerializedObject(prefab.GetComponent<PlayerMenus>());
        var inventory = new SerializedObject(prefab.GetComponent<PlayerInventory>());
        Check(menus.FindProperty("document").objectReferenceValue == document &&
            inventory.FindProperty("document").objectReferenceValue == document &&
            inventory.FindProperty("menus").objectReferenceValue == menus.targetObject,
            "Inventory and menus share the same UI");
        foreach (var field in new[] { "trade", "journal", "wallet", "inventory", "animations", "copy" })
            Check(menus.FindProperty(field).objectReferenceValue != null, "Menu reference: " + field);

        var quests = prefab.GetComponent<PlayerJournal>().Definition.quests.OfType<InteractionQuest>().ToArray();
        var vendors = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(asset => asset != null).Select(asset => asset.GetComponent<NpcVendor>())
            .Where(vendor => vendor != null).ToArray();
        foreach (var shop in shops)
            Check(vendors.Any(v => v.Shop == shop && v.GetComponent<Collider2D>() &&
                (shop.OffersPenRepair || (v.Target && quests.Any(q => q.target == v.Target)))),
                "Vendor and matching repair service or journal target: " + shop.name);
    }

    private static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException("Trade: " + description);
        checks++;
    }
}
