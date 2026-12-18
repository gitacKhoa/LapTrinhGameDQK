using UnityEngine;

// PlayerInteraction đã kiểm tra khoảng cách tới đúng điểm bấm trên cửa.
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
public sealed class HomeEntrance : MonoBehaviour, IInteractable
{
    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && player.isActiveAndEnabled &&
        player.gameObject.scene == gameObject.scene && !player.IsBusy;

    public void Interact(PlayerController player)
    {
        if (CanInteract(player) && player.TryGetComponent<PlayerHome>(out var home))
            home.Enter();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerInventory>(out var inventory) && !inventory.BlocksGameplay)
            inventory.Notify("Chuột phải vào cửa để vào nhà");
    }
}
