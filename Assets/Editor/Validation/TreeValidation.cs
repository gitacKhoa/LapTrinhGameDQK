using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Tool = PlayerToolController.ToolType;

public static class TreeValidation
{
    [MenuItem("Tools/Living Farm/Validate Trees")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run tree validation outside Play Mode.");

        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var input = new SerializedObject(player.GetComponent<PlayerInteraction>());
        var tools = input.FindProperty("config").objectReferenceValue as InteractionConfig;
        Check(tools != null && tools.Damage(Tool.Axe) > 0, "Missing player axe damage");
        var scene = EditorSceneManager.NewPreviewScene();
        var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Trees" });
        try
        {
            Check(paths.Length > 0, "Missing tree prefabs");
            foreach (string guid in paths)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var tree = instance.GetComponent<TreeController>();
                var target = instance.GetComponent<TreeInteraction>();
                var visual = instance.GetComponent<TreeVisual>();
                Check(tree && target && visual && tree.data && tree.data.maxHealth > 0, path);
                Check(new SerializedObject(visual).FindProperty("trunk").objectReferenceValue, "Missing trunk: " + path);
                int initial = tree.data.maxHealth;
                Awake(tree);
                Awake(visual);
                Awake(target);
                Check(tree.currentHealth == initial && tree.InitialHealth == initial, "Initial HP: " + path);
                target.ApplyHit(0);
                Check(tree.currentHealth == initial, "Ignore zero damage: " + path);
                int damage = tools.Damage(Tool.Axe);
                int required = 1 + (initial - 1) / damage;
                // Gộp các nhát trước nhát cuối để kiểm tra cả cấu hình HP rất lớn.
                if (required > 1) target.ApplyHit((required - 1) * damage);
                Check(target.CanTakeHit && !PickaxeHandler.CanHit(target, Tool.Pickaxe), "Last hit: " + path);
                Check(PickaxeHandler.Execute(target, Tool.Axe, damage, (_, impact) => impact() && !impact()) &&
                    tree.IsDepleted && !instance.activeSelf && tree.data.maxHealth == initial,
                    "Only one final impact, no mutation of the shared asset: " + path);
            }
            Debug.Log($"TREE_VALIDATION_OK: {paths.Length} prefabs.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static void Awake(Component component) =>
        component.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(component, null);

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Trees: " + message);
    }
}
