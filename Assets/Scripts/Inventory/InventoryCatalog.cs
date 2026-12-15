using UnityEngine;

// One build-safe reference to the existing data and sprite assets; no copies in Resources.
public sealed class InventoryCatalog : ScriptableObject
{
    private static InventoryCatalog instance;
    public static InventoryCatalog Instance => instance != null
        ? instance : instance = Resources.Load<InventoryCatalog>("InventoryCatalog");

    public ItemData[] items;
    public Sprite dropShadow;

    [Header("Farming")]
    public UnityEngine.Tilemaps.Tile soil;
    public CropData[] crops;

    public CropData GetCrop(ItemData seed)
    {
        if (seed == null || seed.category != ItemCategory.Seed) return null;
        foreach (var crop in crops)
            if (crop != null && crop.seedItem == seed) return crop;
        return null;
    }

    [Header("Inventory UI")]
    public Font font;
    public Sprite panel, plate, slot, selectedSlot, divider;
    public Sprite bag, close, coin, keycap;
    public Sprite sortButton, sortHover, sortDisabled;
    public Sprite bagButton, bagHover;

    public ItemData GetItem(string id)
    {
        foreach (var item in items)
            if (item != null && item.id == id) return item;
        return null;
    }
}
