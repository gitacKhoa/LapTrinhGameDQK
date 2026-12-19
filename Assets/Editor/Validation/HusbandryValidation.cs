using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class HusbandryValidation
{
    [MenuItem("Tools/Living Farm/Validate Husbandry")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run husbandry validation outside Play Mode.");

        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Start_Base.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var owner = roots.SelectMany(r => r.GetComponentsInChildren<PlayerHusbandry>()).Single();
            var pen = roots.SelectMany(r => r.GetComponentsInChildren<AnimalPen>()).Single();
            var menus = roots.SelectMany(r => r.GetComponentsInChildren<PlayerMenus>()).Single();
            Check(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(pen) ==
                "Assets/Prefabs/Building/GrandpasPen.prefab", "Pen prefab in Start_Base");
            Check(new SerializedObject(owner).FindProperty("pen").objectReferenceValue == pen &&
                new SerializedObject(menus).FindProperty("inventory").objectReferenceValue == owner.GetComponent<PlayerInventory>() &&
                owner.GetComponent<PlayerWallet>() &&
                owner.GetComponent<PlayerInventory>() && owner.GetComponent<PlayerTrade>() &&
                owner.GetComponent<PlayerInteraction>() && owner.GetComponent<PlayerJournal>(), "Player bindings");
            Check(roots.SelectMany(r => r.GetComponentsInChildren<NpcVendor>())
                .Any(v => v.Shop && v.Shop.OffersPenRepair), "Repair vendor in Start_Base");
            var config = new SerializedObject(pen);
            Check(pen.RepairPrice > 0 && pen.GetComponent<BoxCollider2D>() &&
                pen.GetComponent<ObjectPlacementData>() && config.FindProperty("gaps").arraySize > 0 &&
                config.FindProperty("fence").objectReferenceValue && config.FindProperty("fenceTile").objectReferenceValue &&
                config.FindProperty("shelter").objectReferenceValue, "Broken fence and repair references");

            var species = config.FindProperty("species");
            var expected = new Dictionary<string, string>
            {
                ["chicken"] = "egg", ["duck"] = "egg", ["cow"] = "milk", ["sheep"] = "wool"
            };
            var catalog = InventoryCatalog.Instance;
            var wheat = catalog.GetItem("wheat");
            var breeds = new HashSet<AnimalData>();
            for (int i = 0; i < species.arraySize; i++)
            {
                var data = species.GetArrayElementAtIndex(i).objectReferenceValue as AnimalData;
                Check(data && breeds.Add(data) && expected.TryGetValue(data.id, out var product) &&
                    wheat && data.feedItem == wheat && data.CaptureCost >= 1 && data.CaptureCost <= 3 &&
                    data.portrait && data.product && data.product.icon && data.product == catalog.GetItem(product),
                    "Species, food and product at index " + i);
            }
            Check(expected.Keys.All(id => breeds.Count(b => b.id == id) == 1), "Missing or duplicate species");
            var ids = new HashSet<string>();
            var animals = config.FindProperty("animals");
            var available = new HashSet<AnimalData>();
            var unregistered = roots.SelectMany(r => r.GetComponentsInChildren<FarmAnimal>(true)).ToHashSet();
            for (int i = 0; i < animals.arraySize; i++)
            {
                var animal = animals.GetArrayElementAtIndex(i).objectReferenceValue as FarmAnimal;
                Check(animal && unregistered.Remove(animal) && !animal.transform.IsChildOf(pen.transform) &&
                    breeds.Contains(animal.Data) && animal.GetComponent<NPCWander>() &&
                    animal.GetComponent<BoxCollider2D>() && animal.GetComponent<Rigidbody2D>(), "Animal " + i);
                var id = new SerializedObject(animal).FindProperty("saveId").stringValue;
                Check(!string.IsNullOrWhiteSpace(id) && ids.Add(id), "Missing or duplicate animal ID: " + id);
                available.Add(animal.Data);
            }
            Check(available.SetEquals(breeds) && unregistered.Count == 0,
                "All animal instances registered");
            var ui = menus.GetComponent<UIDocument>().visualTreeAsset.CloneTree();
            foreach (var button in new[] { "repair-tab", "repair-confirm", "capture-confirm", "husbandry-close" })
                Check(ui.Q<Button>(button) != null, "Missing button: " + button);
            Check(ui.Q("husbandry-screen").Q("herd-rows").Children().OfType<Button>().Count() >= breeds.Count &&
                ui.Q<Label>("repair-price") != null && ui.Q<Label>("pen-status") != null, "Husbandry UI");
            Debug.Log("HUSBANDRY_VALIDATION_OK");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException("Husbandry: " + description);
    }
}
