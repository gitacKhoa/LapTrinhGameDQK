using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class StorageChest : MonoBehaviour, IInteractable
{
    internal const string ItemId = "chest";
    internal const int Capacity = 20;
    internal InventoryModel Contents { get; } = new(InventoryModel.HotbarSize, Capacity - InventoryModel.HotbarSize);
    internal Vector3Int Cell { get; private set; }
    private SpriteRenderer lid;
    private Sprite closedSprite, openSprite;

    internal static StorageChest Spawn(GridManager grid, Vector3Int cell, InventoryCatalog catalog)
    {
        var obj = new GameObject("Rương gỗ");
        SceneManager.MoveGameObjectToScene(obj, grid.gameObject.scene);
        obj.transform.SetParent(grid.transform, false);
        obj.transform.position = grid.CellToWorld(cell) + Vector3.down * 0.5f;
        obj.layer = LayerMask.NameToLayer("InteractableObjects");

        var chest = obj.AddComponent<StorageChest>();
        chest.Cell = cell;
        chest.closedSprite = catalog.GetItem(ItemId).icon;
        chest.openSprite = catalog.OpenChest;
        chest.lid = obj.AddComponent<SpriteRenderer>();
        chest.lid.sortingLayerName = "Entities";
        chest.lid.sortingOrder = 1;
        chest.lid.spriteSortPoint = SpriteSortPoint.Pivot;
        chest.SetOpen(false);
        var box = obj.AddComponent<BoxCollider2D>();
        box.size = Vector2.one * GridManager.GroundObjectWidth;
        box.offset = Vector2.up * 0.5f;
        obj.AddComponent<ObjectPlacementData>().SetPlacementCell(cell);
        return chest;
    }

    public bool CanInteract(PlayerController player) =>
        player != null && !player.IsBusy && !player.IsExhausted;

    public void Interact(PlayerController player)
    {
        if (CanInteract(player) && player.TryGetComponent<PlayerInventory>(out var bag))
            bag.OpenChest(this);
    }

    internal void SetOpen(bool open) => lid.sprite = open ? openSprite : closedSprite;
}
