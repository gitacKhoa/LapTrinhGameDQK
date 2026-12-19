using System;
using System.Linq;
using System.Reflection;
using Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class StaminaValidation
{
    [MenuItem("Tools/Living Farm/Validate Stamina")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || TimeManager.Instance != null)
            throw new InvalidOperationException("Run stamina validation outside Play Mode.");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject Spawn(string name) => (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab"), scene);
            var clock = Spawn("Manager/TimeManager").GetComponent<TimeManager>();
            Invoke(clock, "Awake");
            Invoke(clock, "Start");
            var player = Spawn("Player");
            var vitals = player.GetComponent<PlayerData>();
            var bag = player.GetComponent<PlayerInventory>();
            var home = player.GetComponent<PlayerHome>();
            Invoke(vitals, "Awake");
            Invoke(bag, "Awake");
            Invoke(home, "Awake");
            var controller = player.GetComponent<PlayerController>();
            Invoke(controller, "Awake");

            var ui = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/FarmHUD.uxml").CloneTree();
            Check(ui.Q("health-fill") != null && ui.Q("stamina-fill") != null &&
                ui.Q<Label>("health-value") != null && ui.Q<Label>("stamina-value") != null &&
                ui.Q("stamina-warning") != null && ui.Q<Label>("exhausted-message") != null &&
                ui.Q<Button>("exhausted-sleep") == null, "HUD warning without remote sleep");
            var items = InventoryCatalog.Instance;
            Check(items.items.All(i => !i.edible || i.energyRestore > 0), "Positive food recovery");
            var milk = items.GetItem("milk");
            Check(milk.edible && items.shops.Any(shop => shop.offers.Any(o =>
                o.item == milk && o.direction == TradeDirection.Buy)), "Drink available in a shop");

            for (int i = 0; i < InventoryModel.Capacity; i++) bag.Model.Take(i, int.MaxValue);
            bag.Model.Add(milk, 3);
            bag.Model.Add(items.GetItem("wood"), 1);
            void Eat(int slot) => Invoke(bag, "ConsumeFood", slot);
            void Work(float cost) => Invoke(vitals, "SpendWorkStamina", cost);
            Invoke(vitals, "RestoreVitals", vitals.MaxHealth, vitals.MaxStamina);
            Eat(0);
            Check(bag.Model[0].Count == 3, "Full stamina does not waste food");
            Work(1);
            Eat(1);
            Check(bag.Model[1].Count == 1 && vitals.CurrentStamina == vitals.MaxStamina - 1, "Reject wood");
            Eat(0);
            Check(bag.Model[0].Count == 2 && vitals.CurrentStamina == vitals.MaxStamina, "Clamp and consume one");
            float threshold = new SerializedObject(vitals).FindProperty("tiredThreshold").floatValue;
            Invoke(vitals, "RestoreVitals", 1f, vitals.MaxStamina * threshold);
            Check(vitals.IsTired == (threshold > 0f), "Warn at configured threshold, not at exhaustion");
            Invoke(vitals, "RestoreVitals", 1f, vitals.MaxStamina);
            Work(vitals.MaxStamina - 1);
            Work(3);
            bag.SetOpen(true);
            Eat(0);
            Check(vitals.IsExhausted && !bag.IsOpen && bag.SelectedSlot == 0 && bag.Model[0].Count == 2 &&
                bag.Add(milk, 1) == 1 && controller.IsBusy, "Block ordinary actions when exhausted");
            var speed = (MovementConfig)new SerializedObject(player.GetComponent<PlayerMovement>())
                .FindProperty("config").objectReferenceValue;
            typeof(PlayerController).GetField("moveInput", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(controller, Vector2.right);
            Check(controller.IsMoving && !controller.IsSprinting && speed.ExhaustedSpeed > 0f &&
                speed.ExhaustedSpeed < speed.Speed(false), "Can only walk slowly");
            int day = clock.Day;
            Invoke(home, "Sleep");
            Check(clock.Day == day && vitals.IsExhausted, "Cannot sleep in the field");
            clock.EndDay();
            Check(vitals.IsExhausted && controller.IsMoving, "Time passing is not sleep");
            Invoke(vitals, "RestoreVitals", 1f, 0f);
            Check(vitals.CurrentHealth == 1 && vitals.IsExhausted && bag.BlocksGameplay &&
                controller.IsMoving, "Restore exhausted save without trapping player");
            Debug.Log("STAMINA_VALIDATION_OK");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Invoke(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);

    private static void Check(bool passed, string description)
    {
        if (!passed) throw new InvalidOperationException("Stamina: " + description);
    }
}
