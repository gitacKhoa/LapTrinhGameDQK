using System;
using UnityEngine;

// Phiên giao dịch thuộc người chơi. NPC không biết màn hình nào đang lắng nghe.
[DisallowMultipleComponent]
public sealed class PlayerTrade : MonoBehaviour
{
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerJournal journal;
    private TradeService service;
    private PlayerHusbandry husbandry;

    public NpcVendor Vendor { get; private set; }
    public bool IsOpen => Vendor != null;
    public event Action VendorChanged;

    internal PlayerHusbandry RepairService => IsOpen && Vendor.Shop.OffersPenRepair &&
        husbandry != null && husbandry.HasPen ? husbandry : null;

    private void Awake()
    {
        service = new TradeService(wallet, inventory.Model);
        TryGetComponent(out husbandry);
    }

    internal bool TryRepairPen() => RepairService != null && !husbandry.IsRepaired &&
        inventory.Model.Cursor.IsEmpty && husbandry.TryRepair();

    internal void Open(NpcVendor vendor)
    {
        if (!isActiveAndEnabled || IsOpen || inventory.BlocksGameplay || !inventory.Model.Cursor.IsEmpty ||
            vendor == null || !vendor.CanInteract(GetComponent<PlayerController>())) return;

        var registry = InventoryCatalog.Instance;
        if (registry == null || registry.shops == null || Array.IndexOf(registry.shops, vendor.Shop) < 0) return;
        Vendor = vendor;
        vendor.SetCustomer(this);
        if (journal != null) journal.Events.Interact(vendor.Target);
        VendorChanged?.Invoke();
    }

    public TradeResult Evaluate(TradeOffer offer, int count) =>
        IsOpen ? service.Evaluate(Vendor.Shop, offer, count) : TradeResult.InvalidOffer;

    public TradeResult Execute(TradeOffer offer, int count) =>
        IsOpen ? service.Execute(Vendor.Shop, offer, count) : TradeResult.InvalidOffer;

    public void Close()
    {
        if (ReferenceEquals(Vendor, null)) return;
        if (Vendor != null) Vendor.SetCustomer(null);
        Vendor = null;
        VendorChanged?.Invoke();
    }

    private void OnDisable() => Close();
}
