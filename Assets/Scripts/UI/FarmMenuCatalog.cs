using UnityEngine;

// Shared UI references generated once by the editor setup command.
[CreateAssetMenu(menuName = "Living Farm/UI Menu Catalog", fileName = "FarmMenuCatalog")]
public sealed class FarmMenuCatalog : ScriptableObject
{
    [Header("UI skin")]
    public Sprite panelWood;
    public Sprite panelDark;
    public Sprite buttonGreen;
    public Sprite buttonWood;
    public Sprite buttonRed;
    public Sprite slot;
    public Sprite slotSelected;
    public Sprite ribbonRed;
    public Sprite backpackIcon;
    public Sprite closeIcon;

    [Header("Item data")]
    public ItemData[] items;
}
