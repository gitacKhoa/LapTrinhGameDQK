using System;
using Core;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerHusbandry : MonoBehaviour
{
    [SerializeField] private AnimalPen pen;
    private PlayerInventory inventory;
    private PlayerWallet wallet;
    private PlayerJournal journal;
    private PlayerInteraction interaction;
    private PlayerData vitals;
    private PlayerTrade trade;
    private TimeManager clock;
    private bool committing;

    internal event Action Changed;
    internal event Action<Vector3> PenRepaired;
    internal bool IsOpen { get; private set; }
    internal FarmAnimal Target { get; private set; }
    internal bool HasPen => pen != null && pen.isActiveAndEnabled && pen.gameObject.scene == gameObject.scene;
    internal bool IsRepaired => HasPen && pen.IsRepaired;
    internal int RepairPrice => pen.RepairPrice;
    internal AnimalData[] Species => pen.Species;
    internal long FeedCount => inventory.Model.CountOf(Target.Data.feedItem);

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        wallet = GetComponent<PlayerWallet>();
        journal = GetComponent<PlayerJournal>();
        interaction = GetComponent<PlayerInteraction>();
        vitals = GetComponent<PlayerData>();
        trade = GetComponent<PlayerTrade>();
    }

    // TriggerZone của Player chỉ gợi ý; lệnh thật vẫn phải nhắm đúng đối tượng trong tầm.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!HasPen || inventory.BlocksGameplay) return;
        if (other == pen.Hitbox || other == pen.ShelterHitbox)
            inventory.Notify(IsRepaired ? "Chuột phải vào chuồng để thu sản phẩm." :
                "Chuồng của ông đã hỏng. Gặp người bán ở bên phải chuồng để tân trang.");
        else if (other.TryGetComponent<FarmAnimal>(out var animal) && !animal.InPen &&
            pen.Contains(animal) && animal.Data != null)
            inventory.Notify(IsRepaired
                ? $"Chuột phải để bắt {animal.Data.displayName.ToLowerInvariant()} · {animal.Data.CaptureCost} {animal.Data.feedItem?.displayName}"
                : "Tân trang chuồng tại Tiệm chăn nuôi trước khi bắt vật nuôi.");
        else if (other.TryGetComponent<NpcVendor>(out var vendor) && vendor.Shop != null && vendor.Shop.OffersPenRepair)
            inventory.Notify("Chuột phải để mở Tiệm chăn nuôi.");
    }

    internal bool TryRepair()
    {
        if (!HasPen || IsRepaired || trade.RepairService != this || vitals.IsExhausted ||
            RepairPrice <= 0 || !inventory.Model.Cursor.IsEmpty) return false;

        // Khi ví phát Changed, giao diện phải thấy chuồng đã được sửa.
        if (!wallet.TryExchange(-RepairPrice, () => { pen.SetRepaired(true); return true; })) return false;
        journal.Events.Husbandry(HusbandryAction.Repair);
        PenRepaired?.Invoke(pen.transform.position);
        return true;
    }

    internal void Open(AnimalPen source)
    {
        if (source == pen && CanOpen() && NearPen()) Show(null);
    }

    internal void Open(FarmAnimal animal)
    {
        if (!CanOpen() || !pen.Contains(animal) || !InReach(animal.Hitbox)) return;
        if (animal.Data == null || animal.Data.feedItem == null || animal.Data.product == null)
        {
            Debug.LogError($"Vật nuôi {animal.name}: kiểm tra Animal Data, Feed Item và Product.", animal);
            return;
        }
        if (animal.InPen) Open(pen);
        else Show(animal);
    }

    private bool CanOpen() => isActiveAndEnabled && HasPen && !IsOpen && !inventory.BlocksGameplay &&
        inventory.Model.Cursor.IsEmpty && TimeManager.Instance != null;

    private bool InReach(Collider2D hitbox) => hitbox != null && hitbox.isActiveAndEnabled &&
        interaction.CanReach(hitbox.ClosestPoint(transform.position));

    private bool NearPen() => InReach(pen.Hitbox) || InReach(pen.ShelterHitbox);

    private void Show(FarmAnimal animal)
    {
        Target = animal;
        if (Target != null) Target.WaitForPlayer(true);
        clock = TimeManager.Instance;
        clock.OnDayStarted += UpdateDay;
        inventory.Model.Changed += Refresh;
        IsOpen = true;
        Changed?.Invoke();
    }

    private void UpdateDay(int day) => Refresh();
    private void Refresh()
    {
        if (!committing) Changed?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen) return;
        if (Target != null) Target.WaitForPlayer(false);
        Target = null;
        IsOpen = false;
        inventory.Model.Changed -= Refresh;
        if (clock != null) clock.OnDayStarted -= UpdateDay;
        Changed?.Invoke();
    }

    private void OnDisable() => Close();

    private bool CanCommit => !committing && IsOpen && IsRepaired && !vitals.IsExhausted &&
        inventory.Model.Cursor.IsEmpty && clock != null;

    internal bool TryCapture()
    {
        if (!CanCommit || Target == null || Target.InPen || !InReach(Target.Hitbox)) return false;
        var animal = Target;
        var data = animal.Data;
        committing = true;
        try
        {
            if (!inventory.Model.TryTakeExact(data.feedItem, data.CaptureCost)) return false;
            animal.SetResidence(pen, 0);
            journal.Events.Husbandry(HusbandryAction.Capture);
            Close();
            inventory.Notify($"Đã đưa {data.displayName.ToLowerInvariant()} về chuồng.");
            return true;
        }
        finally { committing = false; }
    }

    internal int Count(AnimalData data) => CountAnimals(data, false);
    internal int Ready(AnimalData data)
    {
        long amount = (long)CountAnimals(data, true) * data.ProductAmount;
        if (amount <= int.MaxValue) return (int)amount;
        Debug.LogError($"Sản lượng {data.displayName} vượt giới hạn số lượng vật phẩm.", data);
        return 0;
    }

    private int CountAnimals(AnimalData data, bool onlyReady)
    {
        int count = 0;
        foreach (var animal in pen.Animals)
            if (animal.InPen && animal.Data == data && (!onlyReady || animal.IsReady(clock.Day)))
                count++;
        return count;
    }

    internal int Collect(AnimalData data, out int overflow)
    {
        overflow = 0;
        if (!CanCommit || Target != null || !NearPen() || data == null || data.product == null) return 0;
        int count = Ready(data);
        if (count == 0) return 0;

        committing = true;
        try
        {
            // Ghi theo từng con: bắt thêm trong ngày không cho thu lại những con cũ.
            foreach (var animal in pen.Animals)
                if (animal.Data == data) animal.Collect(clock.Day);
            overflow = inventory.AddOrDrop(data.product, count, pen.Hitbox.ClosestPoint(transform.position));
            journal.Events.Husbandry(HusbandryAction.Collect);
            return count;
        }
        finally { committing = false; }
    }
}
