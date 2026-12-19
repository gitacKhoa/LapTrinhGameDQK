using UnityEngine;

// One build-safe reference to the existing data and sprite assets; no copies in Resources.
public sealed class InventoryCatalog : ScriptableObject
{
    private static InventoryCatalog instance;
    public static InventoryCatalog Instance => instance != null
        ? instance : instance = Resources.Load<InventoryCatalog>("InventoryCatalog");

    public ItemData[] items;
    public Sprite dropShadow;
    [SerializeField] private Sprite openChest;
    internal Sprite OpenChest => openChest;
    [SerializeField] private PlacedLantern lanternPrefab;
    internal PlacedLantern LanternPrefab => lanternPrefab;
    public Sprite sprinklerActiveA, sprinklerActiveB;

    [System.Serializable]
    internal sealed class WorldItemSettings
    {
        [Header("Nhặt vật phẩm")]
        [SerializeField, Min(0.1f)] internal float pickupRadius = 1.2f;
        [SerializeField, Min(0f)] internal float pickupDelay;
        [SerializeField, Min(0f)] internal float checkInterval = 0.12f;

        [Header("Chuyển động")]
        [SerializeField, Min(0f)] internal float hoverHeight = 0.48f;
        [SerializeField, Min(0f)] internal float hoverAmplitude = 0.07f;
        [SerializeField, Min(0f), Tooltip("Tốc độ góc (radian/giây).")] internal float hoverSpeed = 3.5f;
        [SerializeField, Min(0f)] internal float bounceDuration = 0.35f;
        [SerializeField, Min(0f)] internal float bounceHeight = 0.4f;

        [Header("Hiển thị")]
        [SerializeField] internal string sortingLayer = "Entities";
        [SerializeField] internal int shadowOrder = 2;
        [SerializeField] internal int iconOrder = 3;
        [SerializeField, Min(0.01f)] internal float shadowScale = 1f;
        [SerializeField, Min(0.01f)] internal float iconScale = 1f;
    }

    [SerializeField] private WorldItemSettings worldItems = new();
    internal WorldItemSettings WorldItems => worldItems;

    [System.Serializable]
    private struct ToolBinding
    {
        public ItemData item;
        public PlayerToolController.ToolType action;
    }

    [Header("Tools and drops")]
    [SerializeField] private ToolBinding[] tools;
    public ItemData treeDrop, rockDrop;

    public PlayerToolController.ToolType GetTool(ItemData item)
    {
        if (item != null && tools != null)
            foreach (var entry in tools)
                if (entry.item == item) return entry.action;
        return PlayerToolController.ToolType.None;
    }

    [Header("Trade")]
    public ShopDefinition[] shops;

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
