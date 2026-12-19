using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

// Edit Mode: run from the menu or with -executeMethod FarmingValidation.Run.
public static class FarmingValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Living Farm/Validate Farming")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run farming validation outside Play Mode.");

        checks = 0;
        var scene = EditorSceneManager.NewPreviewScene();
        var randomState = Random.state;
        var grass = ScriptableObject.CreateInstance<Tile>();
        GridManager farm = null;
        try
        {
            Random.InitState(781);
            var root = NewObject(scene, "Farm test", typeof(Grid));
            var ground = NewObject(scene, "Ground", typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();
            ground.transform.SetParent(root.transform, false);
            ground.GetComponent<TilemapRenderer>().sortingLayerName = "Ground";
            var patch = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Environment/Objects/Crops_9.asset");
            Check(patch != null && patch.sprite != null, "Crops_9 tile and sprite resolve");
            var cell = Vector3Int.zero;
            ground.SetTile(cell, grass);
            ground.SetTile(Vector3Int.right, grass);
            ground.SetTile(Vector3Int.left, patch);
            farm = root.AddComponent<GridManager>();
            typeof(GridManager).GetField("tillableGroundTiles", PrivateInstance)
                .SetValue(farm, new List<TileBase> { grass });
            var tuning = new SerializedObject(farm);
            var appearance = tuning.FindProperty("tileAppearance");
            appearance.FindPropertyRelative("wetColor").colorValue = Color.cyan;
            appearance.FindPropertyRelative("soilOrder").intValue = 4;
            appearance.FindPropertyRelative("cropOrder").intValue = 6;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            Invoke(farm, "Awake");
            Invoke(farm, "OnEnable");
            var maps = root.GetComponentsInChildren<Tilemap>();
            var soil = maps.Single(m => m.name == "Farm Soil");
            var plants = maps.Single(m => m.name == "Farm Crops");
            Check(Above(plants, soil) && Above(soil, ground), "Crop > soil > ground sorting");
            Check(soil.GetComponent<TilemapRenderer>().sortingOrder == 4 &&
                plants.GetComponent<TilemapRenderer>().sortingOrder == 6, "Configured layer orders");

            var block = NewObject(scene, "Occupied", typeof(ObjectPlacementData)).GetComponent<ObjectPlacementData>();
            block.SetPlacementCell(Vector3Int.right);
            Check(!farm.TillCell(Vector3Int.right) && !farm.TillCell(Vector3Int.left) && !farm.TillCell(Vector3Int.up),
                "Cannot till occupied, non-tillable or missing terrain");
            var catalog = InventoryCatalog.Instance;
            var carrot = catalog.GetCrop(catalog.GetItem("seed_carrot"));
            Check(carrot != null && catalog.GetCrop(carrot.harvestItem) == null, "Only seeds resolve to crops");
            Check(!farm.TryPlant(cell, carrot) && !farm.TryFertilize(cell) && !farm.WaterTilledCell(cell),
                "Reject sowing, fertilizer and water on bare ground");
            Check(farm.TillCell(cell) && farm.GetSoilTile(cell) == patch && soil.GetTile(cell) == patch &&
                ground.GetTile(cell) == grass, "Till overlays Crops_9 without replacing the ground");
            Check(farm.WaterTilledCell(cell) && soil.GetColor(cell) == Color.cyan &&
                !farm.WaterTilledCell(cell) && !farm.TillCell(cell), "Wet tint and no duplicate soil actions");
            Check(farm.TryPlant(cell, carrot) && farm.GetTileState(cell).IsWet && !farm.TryPlant(cell, carrot),
                "Planting preserves moisture and cannot stack seeds");
            Check(farm.TryFertilize(cell) && !farm.TryFertilize(cell), "Cannot double-apply fertilizer");
            farm.AdvanceDay();
            var state = farm.GetTileState(cell);
            Check(state.DaysGrown == 2 && !state.HasFertilizer && !state.IsWet && soil.GetColor(cell) == Color.white,
                "Wet growth, one fertilizer bonus, and dry tint after day transition");
            farm.AdvanceDay();
            state = farm.GetTileState(cell);
            Check(!state.IsWet && state.DryDays == 1 && !state.IsWilted && state.DaysGrown == 2 &&
                plants.GetSprite(cell) == carrot.GetSprite(2, false), "First dry day pauses growth without wilting");
            farm.AdvanceDay();
            Check(farm.GetTileState(cell).DaysGrown == 2 && farm.GetTileState(cell).IsWilted &&
                carrot.wiltedSprite != null && plants.GetSprite(cell) == carrot.wiltedSprite,
                "Second dry day displays the wilted sprite");
            var wilted = JsonUtility.FromJson<FarmSnapshot>(JsonUtility.ToJson(FarmSnapshot.Capture(scene)));
            farm.AdvanceDay();
            Check(!farm.IsTilled(cell) && !plants.HasTile(cell), "Third dry day removes soil and crop");
            wilted.Restore(scene, catalog);
            Check(farm.GetTileState(cell).IsWilted && plants.GetSprite(cell) == carrot.wiltedSprite,
                "A mid-drought save restores the wilted plant");
            Check(farm.WaterTilledCell(cell) && farm.GetTileState(cell).DryDays == 0 && !farm.GetTileState(cell).IsWilted &&
                plants.GetSprite(cell) == carrot.GetSprite(2, false), "Water revives the plant immediately");
            farm.AdvanceDay();
            Check(farm.GetTileState(cell).DaysGrown == 3, "Water restores growth without reusing fertilizer");
            farm.AdvanceDay();
            Check(farm.GetTileState(cell).HasCrop && !farm.GetTileState(cell).IsWilted, "Water reset the drought timer");
            farm.AdvanceDay();
            Check(farm.GetTileState(cell).IsWilted, "Wilting again requires two consecutive dry days");
            farm.AdvanceDay();
            Check(!farm.IsTilled(cell) && !farm.GetTileState(cell).HasCrop && !soil.HasTile(cell) &&
                !plants.HasTile(cell) && ground.GetTile(cell) == grass, "Drought clears overlays only");
            Check(farm.TillCell(cell), "Can till expired plot again");
            farm.AdvanceDay();
            farm.AdvanceDay();
            Check(farm.IsTilled(cell) && soil.HasTile(cell), "Empty plots survive two dry days");
            farm.AdvanceDay();
            Check(!farm.IsTilled(cell) && !soil.HasTile(cell), "Empty dry plots also expire");
            ValidateLateSowing(scene, farm, plants, carrot);

            foreach (var id in new[] { "carrot", "wheat", "corn", "tomato", "strawberry", "pumpkin", "potato" })
            {
                var crop = AssetDatabase.LoadAssetAtPath<CropData>($"Assets/Data/Crops/Crop_{id}.asset");
                Check(crop != null && catalog.GetCrop(catalog.GetItem("seed_" + id)) == crop &&
                    crop.harvestItem == catalog.GetItem(id), $"Seed and harvest references: {id}");
                ValidateCrop(farm, plants, cell, crop);
                farm.AdvanceDay();
                farm.AdvanceDay();
                farm.AdvanceDay();
            }
            ValidateSave(scene, farm, plants, carrot);
            tuning.Update();
            tuning.FindProperty("growthPerWateredDay").intValue = 2;
            tuning.FindProperty("fertilizerGrowthBonus").intValue = 2;
            tuning.FindProperty("dryDaysUntilWilt").intValue = 3;
            tuning.FindProperty("dryDaysUntilRemoval").intValue = 4;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            // ValidateSave để lại cây một ngày tuổi, đã tưới và bón phân.
            farm.AdvanceDay();
            Check(farm.GetTileState(cell).DaysGrown == Mathf.Min(5, carrot.TotalDaysToReady) &&
                !farm.GetTileState(cell).HasFertilizer, "Configured growth and fertilizer bonus");
            farm.AdvanceDay();
            farm.AdvanceDay();
            Check(!farm.GetTileState(cell).IsWilted, "Configured crop tolerates two dry days");
            farm.AdvanceDay();
            Check(farm.GetTileState(cell).IsWilted, "Configured crop wilts on the third dry day");
            farm.AdvanceDay();
            Check(!farm.IsTilled(cell), "Configured drought clears the plot on the fourth dry day");
            Debug.Log($"FARMING_VALIDATION_OK: {checks} checks passed.");
        }
        finally
        {
            if (farm != null)
            {
                Invoke(farm, "OnDisable");
                Invoke(farm, "OnDestroy");
            }
            EditorSceneManager.ClosePreviewScene(scene);
            UnityEngine.Object.DestroyImmediate(grass);
            Random.state = randomState;
        }
    }

    private static void ValidateLateSowing(Scene scene, GridManager farm, Tilemap plants, CropData carrot)
    {
        var cell = Vector3Int.zero;
        Check(farm.TillCell(cell), "Prepare an unwatered plot");
        farm.AdvanceDay();
        Check(farm.TryPlant(cell, carrot), "Sow after the soil has already been dry for one day");
        farm.AdvanceDay();
        var json = JsonUtility.ToJson(FarmSnapshot.Capture(scene));
        var saved = JsonUtility.FromJson<FarmSnapshot>(json);
        var catalog = InventoryCatalog.Instance;
        farm.AdvanceDay();
        Check(!farm.IsTilled(cell), "Sowing does not reset soil expiration");
        saved.Restore(scene, catalog);
        var state = farm.GetTileState(cell);
        Check(state.DryDays == 2 && !state.IsWilted && state.DaysGrown == 0 &&
            plants.GetSprite(cell) == carrot.GetSprite(0, false), "Restore one dry crop day on two-day-old dry soil");
        var legacy = JsonUtility.FromJson<FarmSnapshot>(json.Replace("\"dryDaysAtSowing\":1,", ""));
        legacy.Restore(scene, catalog);
        Check(farm.GetTileState(cell).IsWilted, "Legacy plots use the saved dry days for the crop");
        var invalid = JsonUtility.FromJson<FarmSnapshot>(json.Replace("\"dryDaysAtSowing\":1", "\"dryDaysAtSowing\":3"));
        Check(!invalid.IsValid(scene, catalog), "Reject a crop drought offset greater than the soil age");
        saved.Restore(scene, catalog);
        Check(farm.WaterTilledCell(cell), "Water a crop sown on dry soil");
        farm.AdvanceDay();
        farm.AdvanceDay();
        farm.AdvanceDay();
        Check(farm.GetTileState(cell).IsWilted, "Water also resets the late-sowing offset");
        farm.AdvanceDay();
    }

    private static void ValidateSave(Scene scene, GridManager farm, Tilemap plants, CropData carrot)
    {
        var cell = Vector3Int.zero;
        var catalog = InventoryCatalog.Instance;
        var tree = NewObject(scene, "Tree", typeof(TreeController), typeof(TreeInteraction));
        var trunk = tree.GetComponent<TreeController>();
        trunk.data = AssetDatabase.LoadAssetAtPath<TreeData>("Assets/Data/Tree/Tree_1_L.asset");
        var axeTarget = tree.GetComponent<TreeInteraction>();
        var rock = NewObject(scene, "Rock", typeof(RockInteraction)).GetComponent<RockInteraction>();
        Invoke(trunk, "Awake");
        Invoke(axeTarget, "Awake");
        Invoke(rock, "Awake");
        var clean = FarmSnapshot.Capture(scene);
        Check(farm.TillCell(cell) && farm.TryPlant(cell, carrot) && farm.WaterTilledCell(cell),
            "Plant before save");
        farm.AdvanceDay();
        Check(farm.WaterTilledCell(cell) && farm.TryFertilize(cell), "Wet and fertilized plot before save");
        axeTarget.ApplyHit(1);
        rock.ApplyHit(0);
        Check(rock.Health == rock.InitialHealth, "Ignore non-positive tool damage");
        rock.ApplyHit(rock.InitialHealth + 1);
        Check(rock.Health == 0, "Clamp overkill to zero for saved resources");
        var json = JsonUtility.ToJson(FarmSnapshot.Capture(scene));
        var snapshot = JsonUtility.FromJson<FarmSnapshot>(json);
        var unknown = JsonUtility.FromJson<FarmSnapshot>(json.Replace(carrot.seedItem.id, "missing_seed"));
        Check(snapshot.IsValid(scene, catalog) && !unknown.IsValid(scene, catalog), "Validate crop IDs");

        clean.Restore(scene, catalog);
        Check(!farm.IsTilled(cell) && !plants.HasTile(cell) && rock.CanTakeHit &&
            rock.Health == rock.InitialHealth && trunk.currentHealth == trunk.InitialHealth,
            "Loading older save clears newer plots and resets resource nodes");

        axeTarget.ApplyHit(trunk.InitialHealth);
        snapshot.Restore(scene, catalog);
        var state = farm.GetTileState(cell);
        Check(state.Crop == carrot && state.IsWet && state.HasFertilizer && state.DaysGrown == 1 &&
            plants.GetSprite(cell) == carrot.GetSprite(1, false), "Restore exact crop state and sprite");
        Check(axeTarget.CanTakeHit && trunk.currentHealth == trunk.InitialHealth - 1 &&
            !rock.gameObject.activeSelf && rock.Health == 0, "Restore partial damage and depletion");
    }

    private static void ValidateCrop(GridManager farm, Tilemap plants, Vector3Int cell, CropData crop)
    {
        string id = crop.id;
        Check(farm.TillCell(cell) && farm.TryPlant(cell, crop), $"Sow {id}");
        int day = 0;
        for (int stage = 0; stage < crop.daysPerStage.Length; stage++)
        {
            for (int n = 0; n < crop.daysPerStage[stage]; n++, day++)
            {
                var state = farm.GetTileState(cell);
                Check(state.Crop == crop && state.DaysGrown == day && !state.IsReady &&
                      crop.stageSprites[stage] != null && plants.GetSprite(cell) == crop.stageSprites[stage],
                    $"{id} stage {stage}, day {day}");
                Check(!farm.TryHarvest(cell, out var early) && early.IsEmpty && farm.WaterTilledCell(cell),
                    $"Reject early harvest, accept water: {id} day {day}");
                farm.AdvanceDay();
            }
        }

        Check(farm.GetTileState(cell).IsReady && plants.GetSprite(cell) == crop.stageSprites[crop.daysPerStage.Length], $"Ripe {id}");
        farm.AdvanceDay();
        Check(farm.GetTileState(cell).IsReady, $"Ripe crop is still harvestable after one dry day: {id}");
        Check(farm.TryHarvest(cell, out var harvest) && harvest.Item == crop.harvestItem &&
            harvest.Count >= crop.harvestYield.x && harvest.Count <= crop.harvestYield.y, $"Yield of {id}");
        Check(!farm.TryHarvest(cell, out _) && farm.IsTilled(cell) &&
            farm.GetTileState(cell).HasCrop == crop.regrows && plants.HasTile(cell) == crop.regrows,
            $"No duplicate harvest and correct plant retention: {id}");
        if (!crop.regrows) return;
        for (int i = 0; i < crop.regrowDays; i++)
        {
            Check(!farm.GetTileState(cell).IsReady && farm.WaterTilledCell(cell), $"{id} regrowth day {i}");
            farm.AdvanceDay();
        }
        Check(farm.TryHarvest(cell, out var next) && next.Item == crop.harvestItem, $"Second harvest of {id}");
    }

    private static bool Above(Tilemap upper, Tilemap lower)
    {
        var a = upper.GetComponent<TilemapRenderer>();
        var b = lower.GetComponent<TilemapRenderer>();
        return a.sortingLayerID == b.sortingLayerID ? a.sortingOrder > b.sortingOrder :
            SortingLayer.GetLayerValueFromID(a.sortingLayerID) > SortingLayer.GetLayerValueFromID(b.sortingLayerID);
    }

    private static GameObject NewObject(Scene scene, string name, params Type[] components)
    {
        var obj = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave, components);
        SceneManager.MoveGameObjectToScene(obj, scene);
        obj.hideFlags = HideFlags.None;
        return obj;
    }

    private static void Invoke(MonoBehaviour component, string method) =>
        component.GetType().GetMethod(method, PrivateInstance).Invoke(component, null);

    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException("Farming: " + label);
        checks++;
    }
}
