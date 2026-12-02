using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FarmMenuCatalogSetup
{
    const string OutputFolder = "Assets/Resources";
    const string OutputPath = OutputFolder + "/FarmMenuCatalog.asset";

    [MenuItem("Tools/Living Farm/Create or Update Menu Catalog")]
    public static void CreateOrUpdate()
    {
        EnsureFolder(OutputFolder);
        var catalog = AssetDatabase.LoadAssetAtPath<FarmMenuCatalog>(OutputPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<FarmMenuCatalog>();
            AssetDatabase.CreateAsset(catalog, OutputPath);
        }

        catalog.panelWood = Load<Sprite>("Assets/Art/UI/Sprites/ui_panel_wood.png");
        catalog.panelDark = Load<Sprite>("Assets/Art/UI/Sprites/ui_panel_dark.png");
        catalog.buttonGreen = Load<Sprite>("Assets/Art/UI/Sprites/ui_btn_green_normal.png");
        catalog.buttonWood = Load<Sprite>("Assets/Art/UI/Sprites/ui_btn_wood_normal.png");
        catalog.buttonRed = Load<Sprite>("Assets/Art/UI/Sprites/ui_btn_red_normal.png");
        catalog.slot = Load<Sprite>("Assets/Art/UI/Sprites/ui_slot.png");
        catalog.slotSelected = Load<Sprite>("Assets/Art/UI/Sprites/ui_slot_selected.png");
        catalog.ribbonRed = Load<Sprite>("Assets/Art/UI/Sprites/ui_ribbon_red.png");
        catalog.backpackIcon = Load<Sprite>("Assets/Art/UI/Icons/icon_backpack.png");
        catalog.closeIcon = Load<Sprite>("Assets/Art/UI/Icons/icon_close.png");
        catalog.items = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Data/Items" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<ItemData>)
            .Where(item => item != null)
            .OrderBy(item => item.category)
            .ThenBy(item => item.displayName)
            .ToArray();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Selection.activeObject = catalog;
        Debug.Log($"Living Farm: menu catalog updated with {catalog.items.Length} items.");
    }

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder("Assets", "Resources");
    }
}
