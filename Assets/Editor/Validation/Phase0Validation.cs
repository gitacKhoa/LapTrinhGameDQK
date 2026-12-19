using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Deterministic Edit Mode checks; no NUnit/package changes and no saved scene edits.
public static class Phase0Validation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Living Farm/Validate Phase 0")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 0 validation outside Play Mode.");

        checks = 0;
        // Preview scenes do not require saving or replacing any open user scene.
        var testScene = EditorSceneManager.NewPreviewScene();
        var extraScene = default(Scene);
        var temporaryAssets = new List<UnityEngine.Object>();
        PlayerInteraction interaction = null;
        PlayerToolController tools = null;
        GridManager manager = null;
        try
        {
            var gridObject = NewObject(testScene, "Phase0 Grid", typeof(Grid));
            var ground = NewTilemap(gridObject.transform, "Ground");
            var soil = NewTilemap(gridObject.transform, "Soil");
            var groundTile = ScriptableObject.CreateInstance<Tile>();
            var soilTile = ScriptableObject.CreateInstance<Tile>();
            temporaryAssets.Add(groundTile);
            temporaryAssets.Add(soilTile);
            var authoredCell = new Vector3Int(4, 0, 0);
            soil.SetTile(authoredCell, soilTile);
            ground.SetTile(Vector3Int.zero, groundTile);
            ground.SetTile(Vector3Int.right, groundTile);
            manager = gridObject.AddComponent<GridManager>();
            Set(manager, "tilledRuleTile", soilTile);
            Set(manager, "tillableGroundTiles", new List<TileBase> { groundTile });
            Invoke(manager, "Awake");
            Invoke(manager, "OnEnable");

            Check(manager.IsTilled(authoredCell), "Authored soil initializes runtime state");
            Check(!manager.WaterTilledCell(Vector3Int.zero), "Cannot water untilled ground");
            Check(manager.TillCell(Vector3Int.zero), "Till valid ground");
            Check(manager.IsTilled(Vector3Int.zero) && soil.HasTile(Vector3Int.zero), "Soil state and tile agree");
            Check(manager.WaterTilledCell(Vector3Int.zero), "Water tilled ground");
            Check(manager.GetTileState(Vector3Int.zero).IsWet && soil.GetColor(Vector3Int.zero) != Color.white,
                "Water updates state AND tint");
            Check(!manager.TillCell(Vector3Int.zero) && manager.GetTileState(Vector3Int.zero).IsWet,
                "Repeated hoe does not erase or dry soil");
            Check(!manager.WaterTilledCell(Vector3Int.zero), "Repeated watering is a no-op");
            manager.SetTileState(Vector3Int.zero, new TileState { IsTilled = true });
            Check(soil.GetColor(Vector3Int.zero) == Color.white, "Dry assignment resets tint");
            manager.SetTileState(Vector3Int.zero, new TileState { IsWet = true });
            Check(!soil.HasTile(Vector3Int.zero) && !manager.GetTileState(Vector3Int.zero).IsWet,
                "Untilled assignment removes tile and normalizes moisture");
            manager.TillNewCell(Vector3Int.zero);
            manager.WaterCell(Vector3Int.zero);
            Check(manager.GetTileState(Vector3Int.zero).IsWet && soil.GetColor(Vector3Int.zero) != Color.white,
                "Legacy convenience methods use the same state/visual path");

            var treeObject = NewObject(testScene, "Phase0 Tree");
            var tree = treeObject.AddComponent<TreeController>();
            tree.data = AssetDatabase.LoadAssetAtPath<TreeData>("Assets/Data/Tree/Tree_1_L.asset");
            var treeInteraction = treeObject.AddComponent<TreeInteraction>();
            var placement = treeObject.AddComponent<ObjectPlacementData>();
            Invoke(tree, "Awake");
            Invoke(treeInteraction, "Awake");
            placement.SetPlacementCell(Vector3Int.right);
            Check(manager.IsOccupiedByObject(Vector3Int.right), "Placement event indexes a tree");
            Check(!manager.TillCell(Vector3Int.right), "Occupied ground cannot be tilled");
            manager.SetTileState(Vector3Int.right, new TileState { IsTilled = true });
            Check(!manager.WaterTilledCell(Vector3Int.right), "Occupied soil cannot be watered");

            var cameraObject = NewObject(testScene, "Phase0 Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var localCamera = cameraObject.GetComponent<Camera>();
            extraScene = EditorSceneManager.NewPreviewScene();
            var foreignGrid = NewObject(extraScene, "Foreign Grid", typeof(GridManager)).GetComponent<GridManager>();
            var foreignCamera = NewObject(extraScene, "Foreign Camera", typeof(Camera)).GetComponent<Camera>();
            foreignCamera.tag = "MainCamera";

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            Check(playerPrefab != null && playerPrefab.GetComponent<PlayerAnimationController>() != null,
                "Player prefab resolves the renamed animation script with its original GUID");
            var playerObject = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, testScene);
            var player = playerObject.GetComponent<PlayerController>();
            tools = playerObject.GetComponent<PlayerToolController>();
            interaction = playerObject.GetComponent<PlayerInteraction>();
            Set(interaction, "gridManager", foreignGrid);
            Set(interaction, "mainCamera", foreignCamera);
            Invoke(interaction, "Awake");
            Check(Get(interaction, "gridManager") == manager, "Interaction binds to its own scene's grid");
            Check(Get(interaction, "mainCamera") == localCamera, "Interaction binds to its own scene's camera");
            ValidateReach(interaction, localCamera, testScene);
            for (int i = 0; i < 3; i++)
            {
                Invoke(interaction, "OnEnable");
                Check(SubscriberCount(player, "RightClickRequested") == 1 &&
                    SubscriberCount(player, "AttackActionRequested") == 1, "Exactly one event subscription");
                Invoke(interaction, "OnDisable");
                Check(SubscriberCount(player, "RightClickRequested") == 0 &&
                    SubscriberCount(player, "AttackActionRequested") == 0, "Event subscriptions are removed");
            }

            tools.SelectTool(PlayerToolController.ToolType.Hoe);
            Check(!PickaxeHandler.CanHit(treeInteraction, tools.CurrentTool), "Hoe cannot chop trees");
            tools.SelectNextTool();
            Check(tools.CurrentTool == PlayerToolController.ToolType.WateringCan, "Next selects watering can");
            tools.SelectNextTool();
            Check(PickaxeHandler.CanHit(treeInteraction, tools.CurrentTool), "Axe can chop a live tree");
            tools.SelectPreviousTool();
            Check(tools.CurrentTool == PlayerToolController.ToolType.WateringCan, "Previous cycles backward");
            var small = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Rocks/Rock_5.prefab"), testScene);
            var large = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Rocks/Rock_1.prefab"), testScene);
            var pebble = small.GetComponent<RockInteraction>();
            var boulder = large.GetComponent<RockInteraction>();
            tools.SelectTool(PlayerToolController.ToolType.Pickaxe);
            Check(tools.CurrentTool == PlayerToolController.ToolType.Pickaxe &&
                PickaxeHandler.CanHit(boulder, tools.CurrentTool) && PickaxeHandler.CanHit(pebble, tools.CurrentTool)
                && !PickaxeHandler.CanHit(treeInteraction, tools.CurrentTool), "Pickaxe mines rocks only");
            tools.SelectNextTool();
            Check(tools.CurrentTool == PlayerToolController.ToolType.Hammer &&
                !PickaxeHandler.CanHit(boulder, tools.CurrentTool) && PickaxeHandler.CanHit(pebble, tools.CurrentTool)
                && !PickaxeHandler.CanHit(treeInteraction, tools.CurrentTool), "Hammer breaks small rocks only");
            int previousHealth = pebble.Health;
            pebble.ApplyHit(1);
            Check(pebble.Health == previousHealth - 1, "Small rock loses one health");
            pebble.ApplyHit(previousHealth);
            pebble.ApplyHit(previousHealth);
            Check(pebble.Health == 0 && !small.activeSelf && !pebble.CanTakeHit, "Depleted rock rejects further hits");
            tools.SelectTool(PlayerToolController.ToolType.Hoe);
            tools.SelectPreviousTool();
            var bag = player.GetComponent<PlayerInventory>();
            Check(bag.SelectedSlot == bag.Model.HotbarCount - 1,
                "Tool selection wraps backward");
            var initialHealth = tree.currentHealth;
            var config = (InteractionConfig)Get(interaction, "config");
            int damage = config.Damage(PlayerToolController.ToolType.Axe);
            Check(damage > 0, "Axe damage is configured");
            treeInteraction.ApplyHit(damage);
            Check(tree.currentHealth == Mathf.Max(0, initialHealth - damage), "Axe uses configured damage");
            treeInteraction.ApplyHit(initialHealth);
            // Explicit lifecycle calls: these checks run in Edit Mode, not Play Mode.
            Invoke(placement, "OnDisable");
            Check(!treeObject.activeSelf && !manager.IsOccupiedByObject(Vector3Int.right),
                "Depleted tree is inactive and releases its footprint");
            treeInteraction.ApplyHit(damage);
            Check(tree.currentHealth == 0, "Depleted tree cannot take extra damage");

            ValidatePrefabs();
            Debug.Log($"PHASE0_VALIDATION_OK: {checks} checks passed (Edit Mode).");
        }
        finally
        {
            if (interaction != null) Invoke(interaction, "OnDisable");
            if (tools != null) Invoke(tools, "OnDisable");
            if (manager != null) Invoke(manager, "OnDisable");
            if (extraScene.IsValid()) EditorSceneManager.ClosePreviewScene(extraScene);
            EditorSceneManager.ClosePreviewScene(testScene);
            foreach (var asset in temporaryAssets) UnityEngine.Object.DestroyImmediate(asset);
        }
    }

    public static void RunBatch()
    {
        string resultPath = System.IO.Path.Combine(Application.dataPath, ".phase0-validation-result.txt");
        try
        {
            Run();
            System.IO.File.WriteAllText(resultPath, $"PASS: {checks} Edit Mode checks.");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            System.IO.File.WriteAllText(resultPath, "FAIL: " + exception);
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void ValidateReach(PlayerInteraction interaction, Camera camera, Scene scene)
    {
        var config = Get(interaction, "config") as InteractionConfig;
        Check(config != null && config.radius > 0 && config.actionDuration > 0, "Interaction settings on player");
        Check(config.Damage(PlayerToolController.ToolType.Axe) > 0 &&
              config.Damage(PlayerToolController.ToolType.Pickaxe) > 0 &&
              config.Damage(PlayerToolController.ToolType.Hammer) > 0 &&
              config.Damage(PlayerToolController.ToolType.Hoe) == 0, "Tool damage settings");
        var movement = interaction.GetComponent<PlayerMovement>();
        var speed = Get(movement, "config") as MovementConfig;
        Check(speed && speed.Speed(false) > 0 && speed.Speed(true) >= speed.Speed(false), "Movement settings");
        Check(InteractionRange.Contains(new Vector2(-4, -3), Vector2.zero, 5), "Inclusive circular boundary");
        Check(!InteractionRange.Contains(Vector2.zero, new Vector2(2.2f, 2.2f), 3), "Diagonal outside radius");
        Check(!InteractionRange.Contains(Vector2.zero, Vector2.zero, -1), "Invalid radius is not squared");

        var prefab = Get(interaction, "selectorPrefab") as TargetSelector;
        Check(prefab != null && Get(prefab, "inRangeSprite") && Get(prefab, "outOfRangeSprite") &&
            Get(prefab, "inRangeSprite") != Get(prefab, "outOfRangeSprite"), "Both selector sprites assigned");
        var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, scene);
        Invoke(interaction, "Start");
        Check(Get(placed.GetComponent<TargetSelector>(), "player") == interaction &&
            interaction.GetComponentInChildren<TargetSelector>() == null, "Reuse scene selector");

        // Two points in one tile, on opposite sides of the player's reach.
        var menus = interaction.GetComponent<PlayerMenus>();
        menus.enabled = false; // Isolate the projection test from the title/pause screens.
        var edge = new Vector3(4.5f, 0.5f, 0f);
        interaction.transform.position = edge - config.radius * Vector3.right;
        camera.transform.position = edge + 10f * Vector3.back;
        camera.orthographic = true;
        camera.pixelRect = new Rect(0, 0, 800, 600);
        float delta = Mathf.Min(0.1f, config.radius * 0.5f);
        var near = camera.WorldToScreenPoint(edge - delta * Vector3.right);
        var far = camera.WorldToScreenPoint(edge + delta * Vector3.right);
        Check(interaction.TryPreview(near, out var first, out var nearReach) && nearReach, "Near cursor in reach");
        Check(interaction.TryPreview(far, out var second, out var farReach) && !farReach && first == second,
            "Range uses cursor rather than the snapped cell center");
        var previous = interaction.TargetCell;
        interaction.Interact(far);
        interaction.InteractWithCell(edge + delta * Vector3.right);
        Check(interaction.TargetCell == previous, "Distant clicks never select a cell");
        menus.enabled = true;
    }

    private static void ValidatePrefabs()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Trees" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Check(prefab.GetComponents<TreeController>().Length == 1 &&
                prefab.GetComponents<TreeInteraction>().Length == 1 &&
                prefab.GetComponents<ObjectPlacementData>().Length == 1,
                $"Single tree state/interaction/placement owner: {path}");
            foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                    $"No missing scripts: {path}/{child.name}");
        }
        var rock = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Rocks/Rock_2.prefab");
        Check(rock.GetComponents<ObjectPlacementData>().Length == 1, "Rock_2 has one placement component");
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Rocks" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var sprite in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                Check(sprite.GetComponents<RockInteraction>().Length == 1 &&
                    GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(sprite.gameObject) == 0,
                    $"One valid rock interaction per sprite: {path}/{sprite.name}");
        }
        var oldGrid = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Manager/WorldManager.prefab");
        Check(Get(oldGrid.GetComponent<GridManager>(), "tilledRuleTile") != null,
            "FormerlySerializedAs preserves the old tilledTile reference");
    }

    private static Tilemap NewTilemap(Transform parent, string name)
    {
        var obj = NewObject(parent.gameObject.scene, name, typeof(Tilemap));
        obj.transform.SetParent(parent);
        return obj.GetComponent<Tilemap>();
    }

    private static GameObject NewObject(Scene scene, string name, params Type[] components)
    {
        var obj = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave, components);
        SceneManager.MoveGameObjectToScene(obj, scene);
        obj.hideFlags = HideFlags.None;
        return obj;
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Phase 0: " + description);
        checks++;
    }

    private static void Set(object target, string name, object value) =>
        target.GetType().GetField(name, PrivateInstance).SetValue(target, value);
    private static UnityEngine.Object Get(object target, string name) =>
        target.GetType().GetField(name, PrivateInstance).GetValue(target) as UnityEngine.Object;
    private static void Invoke(object target, string name) =>
        target.GetType().GetMethod(name, PrivateInstance).Invoke(target, null);
    private static int SubscriberCount(object target, string name) =>
        (target.GetType().GetField(name, PrivateInstance).GetValue(target) as Delegate)?.GetInvocationList().Length ?? 0;
}
