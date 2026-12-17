using UnityEngine;

// Cùng một prefab hành vi cho mọi quầy: không so sánh tên NPC hay ID vật phẩm.
[DisallowMultipleComponent]
public sealed class NpcVendor : MonoBehaviour, IInteractable
{
    [SerializeField] private ShopDefinition shop;
    [SerializeField] private JournalTarget target;
    [SerializeField] private NPCWander wander;
    [SerializeField] private SpriteRenderer portrait;
    private PlayerTrade customer;

    public ShopDefinition Shop => shop;
    public JournalTarget Target => target;
    public Sprite Portrait => portrait == null ? null : portrait.sprite;

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && shop != null && customer == null &&
        player != null && player.isActiveAndEnabled && !player.IsBusy &&
        player.gameObject.scene == gameObject.scene;

    public void Interact(PlayerController player)
    {
        if (CanInteract(player) && player.TryGetComponent<PlayerTrade>(out var trade))
            trade.Open(this);
    }

    internal void SetCustomer(PlayerTrade value)
    {
        customer = value;
        if (wander != null) wander.SetTalking(value != null);
    }

    private void OnDisable()
    {
        if (customer != null) customer.Close();
    }
}
