using UnityEngine;

// Kiểm tra cả khoảng cách thực khi nhân vật chạm cửa mà không bấm chuột.
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
public sealed class HomeEntrance : MonoBehaviour, IInteractable
{
    private BoxCollider2D doorway;

    private void Awake() => doorway = GetComponent<BoxCollider2D>();

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && player.isActiveAndEnabled &&
        player.gameObject.scene == gameObject.scene && !player.NavigationBlocked &&
        doorway != null && doorway.enabled && player.TryGetComponent<PlayerInteraction>(out var interaction) &&
        interaction.CanReach(doorway.ClosestPoint(player.transform.position));

    public void Interact(PlayerController player)
    {
        if (player != null && player.TryGetComponent<PlayerHome>(out var home))
            home.Enter(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player != null && player.IsExhausted)
        {
            Interact(player);
            return;
        }
        if (player != null && player.TryGetComponent<PlayerInventory>(out var inventory) && !inventory.BlocksGameplay)
            inventory.Notify("Chuột phải vào cửa để vào nhà");
    }
}
