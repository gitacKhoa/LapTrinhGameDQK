using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(ObjectPlacementData))]
public sealed class PlacedLantern : MonoBehaviour, IInteractable
{
    internal const string ItemId = "lantern";
    [SerializeField] private LanternLight glow;
    internal Vector3Int Cell => GetComponent<ObjectPlacementData>().BottomLeftCell;

    internal LanternLight CreateCarriedLight(Transform player)
    {
        var carried = Instantiate(glow, player, false);
        carried.transform.localPosition = Vector3.up * 0.65f;
        return carried;
    }

    internal void Spawn(GridManager grid, Vector3Int cell)
    {
        var placed = Instantiate(this, grid.CellToWorld(cell), Quaternion.identity, grid.transform);
        placed.GetComponent<ObjectPlacementData>().SetPlacementCell(cell);
    }

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && !player.IsBusy && !player.IsExhausted;

    public void Interact(PlayerController player)
    {
        if (!CanInteract(player) || !player.TryGetComponent<PlayerInventory>(out var inventory)) return;
        var item = InventoryCatalog.Instance.GetItem(ItemId);
        if (inventory.CollectFrom(item, 1, transform.position) != 0) return;
        gameObject.SetActive(false);
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
    }
}
