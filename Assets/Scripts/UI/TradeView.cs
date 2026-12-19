using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Một màn hình dùng lại cho mọi quầy. Phân trang theo số hàng đã kéo sẵn trong UI Builder.
internal sealed class TradeView : MenuView
{
    private readonly PlayerTrade trade;
    private readonly PlayerWallet wallet;
    private readonly InventoryModel inventory;
    private readonly MenuText copy;
    private readonly Button buy, sell, back, next, minus, plus, confirm;
    private readonly Label balance, owned, quantity, total, feedback, pageNumber;
    private readonly Button repairTab, repairConfirm;
    private readonly Label repairPrice, repairStatus;
    private readonly VisualElement offerList, pager, itemOrder, repairGuide, repairOrder;
    private bool showingRepair;
    private readonly List<Button> rows = new();
    private readonly List<TradeOffer> offers = new();
    private int selected, count;
    private TradeDirection direction;
    private int Start => selected / rows.Count * rows.Count;

    public TradeView(VisualElement root, PlayerTrade trade, InventoryModel inventory,
        PlayerWallet wallet, MenuText copy) : base(root)
    {
        this.trade = trade;
        this.inventory = inventory;
        this.wallet = wallet;
        this.copy = copy;
        balance = root.Q<Label>("shop-balance");
        owned = root.Q<Label>("owned");
        quantity = root.Q<Label>("quantity");
        total = root.Q<Label>("total");
        feedback = root.Q<Label>("status");
        pageNumber = root.Q<Label>("item-page");
        offerList = root.Q("offers");
        pager = root.Q("offer-pages");
        itemOrder = root.Q("item-order");
        repairGuide = root.Q("repair-guide");
        repairOrder = root.Q("repair-order");
        repairPrice = root.Q<Label>("repair-price");
        repairStatus = root.Q<Label>("repair-status");
        repairTab = Listen("repair-tab", ShowRepair);
        repairConfirm = Listen("repair-confirm", ConfirmRepair);
        buy = Listen("buy", () => ChooseTab(TradeDirection.Buy));
        sell = Listen("sell", () => ChooseTab(TradeDirection.Sell));
        back = Listen("items-back", () => Choose(Start - rows.Count));
        next = Listen("items-next", () => Choose(Start + rows.Count));
        minus = Listen("less", () => { if (count > 1) count--; Refresh(); });
        plus = Listen("more", () => { if (count < int.MaxValue) count++; Refresh(); });
        confirm = Listen("confirm", Commit);
        Listen("shop-close", trade.Close);
        foreach (var entry in offerList.Children())
        {
            int offset = rows.Count;
            rows.Add(Listen(entry.Q<Button>(), () => Choose(Start + offset)));
        }
    }

    public void Show(NpcVendor vendor)
    {
        SetOpen(vendor != null);
        offers.Clear();
        if (!IsOpen) return;
        Root.Q<Label>("shop-title").text = vendor.Shop.displayName;
        Root.Q<Label>("greeting").text = vendor.Shop.greeting;
        Root.Q("portrait").style.backgroundImage = new StyleBackground(vendor.Portrait);
        bool canBuy = false, canSell = false;
        foreach (var offer in vendor.Shop.offers)
        {
            if (offer?.item == null) continue;
            canBuy |= offer.direction == TradeDirection.Buy;
            canSell |= offer.direction == TradeDirection.Sell;
        }
        buy.SetEnabled(canBuy);
        sell.SetEnabled(canSell);
        repairTab.EnableInClassList("is-hidden", trade.RepairService == null);
        ChooseTab(canBuy ? TradeDirection.Buy : TradeDirection.Sell);
    }

    private void SetRepairMode(bool show)
    {
        showingRepair = show;
        repairTab.EnableInClassList("current", show);
        buy.EnableInClassList("current", !show && direction == TradeDirection.Buy);
        sell.EnableInClassList("current", !show && direction == TradeDirection.Sell);
        itemOrder.EnableInClassList("is-hidden", show);
        offerList.EnableInClassList("is-hidden", show);
        repairGuide.EnableInClassList("is-hidden", !show);
        repairOrder.EnableInClassList("is-hidden", !show);
    }

    private void ShowRepair()
    {
        if (!IsOpen || trade.RepairService == null) return;
        SetRepairMode(true);
        pager.AddToClassList("is-hidden");
        Refresh();
    }

    private void ConfirmRepair()
    {
        if (!IsOpen || !showingRepair) return;
        bool success = trade.TryRepairPen();
        Refresh();
        if (!success && repairConfirm.enabledSelf) repairStatus.text = "Không thể tân trang lúc này.";
    }

    private void RefreshRepair()
    {
        var service = trade.RepairService;
        if (service == null)
        {
            repairConfirm.SetEnabled(false);
            repairStatus.text = "Không tìm thấy chuồng.";
            return;
        }
        int price = service.RepairPrice;
        bool repaired = service.IsRepaired;
        repairPrice.text = price.ToString();
        repairConfirm.SetEnabled(!repaired && wallet.CanAfford(price));
        repairConfirm.text = repaired ? "Đã tân trang" : "Xác nhận tân trang";
        repairStatus.EnableInClassList("success", repaired);
        repairStatus.text = repaired ? "Chuồng đã sẵn sàng đón vật nuôi!" :
            wallet.CanAfford(price) ? $"Sau khi trả còn {wallet.Balance - price} vàng." :
            $"Còn thiếu {price - wallet.Balance} vàng.";
    }

    private void ChooseTab(TradeDirection tab)
    {
        direction = tab;
        SetRepairMode(false);
        offers.Clear();
        foreach (var offer in trade.Vendor.Shop.offers)
            if (offer?.item != null && offer.direction == tab) offers.Add(offer);
        Choose(0);
    }

    private void Choose(int index)
    {
        selected = Mathf.Clamp(index, 0, Mathf.Max(0, offers.Count - 1));
        count = 1;
        for (int i = 0; i < rows.Count; i++)
        {
            int offset = Start + i;
            var row = rows[i];
            row.parent.EnableInClassList("is-hidden", offset >= offers.Count);
            if (offset >= offers.Count) continue;
            var offer = offers[offset];
            row.EnableInClassList("current", offset == selected);
            row.Q<Label>("offer-name").text = offer.item.displayName;
            row.Q<Label>("offer-price").text = offer.UnitPrice.ToString();
            row.Q("offer-icon").style.backgroundImage = new StyleBackground(offer.item.icon);
        }

        int pages = (offers.Count + rows.Count - 1) / rows.Count;
        pager.EnableInClassList("is-hidden", pages <= 1);
        pageNumber.text = $"{Start / rows.Count + 1} / {pages}";
        back.SetEnabled(Start > 0);
        next.SetEnabled(Start + rows.Count < offers.Count);
        var item = offers.Count == 0 ? null : offers[selected].item;
        Root.Q<Label>("item-name").text = item == null ? "" : item.displayName;
        Root.Q<Label>("item-description").text = item == null ? "" : item.description;
        Root.Q("item-icon").style.backgroundImage = new StyleBackground(item == null ? null : item.icon);
        confirm.text = direction == TradeDirection.Buy ? buy.text : sell.text;
        Refresh();
    }

    public void Refresh()
    {
        if (!IsOpen || !trade.IsOpen) return;
        balance.text = wallet.Balance.ToString();
        if (showingRepair) { RefreshRepair(); return; }
        var offer = offers.Count == 0 ? null : offers[selected];
        var result = trade.Evaluate(offer, count);
        owned.text = offer == null ? "" : inventory.CountOf(offer.item).ToString();
        quantity.text = count.ToString();
        total.text = offer == null ? "" : ((long)offer.UnitPrice * count).ToString();
        minus.SetEnabled(count > 1);
        plus.SetEnabled(count < int.MaxValue && trade.Evaluate(offer, count + 1) == TradeResult.Success);
        confirm.SetEnabled(result == TradeResult.Success);
        feedback.RemoveFromClassList("success");
        feedback.text = result == TradeResult.Success ? "" : copy.Message(result, direction);
    }

    private void Commit()
    {
        if (!IsOpen || showingRepair || offers.Count == 0) return;
        var result = trade.Execute(offers[selected], count);
        Refresh();
        feedback.EnableInClassList("success", result == TradeResult.Success);
        feedback.text = result == TradeResult.Success
            ? $"{copy.Message(result, direction)}: {offers[selected].item.displayName} × {count}"
            : copy.Message(result, direction);
    }
}
