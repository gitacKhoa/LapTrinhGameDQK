using System;

public enum TradeResult
{
    Success, InvalidOffer, InvalidQuantity, CursorBusy, InsufficientFunds,
    InventoryFull, NotEnoughItems, BalanceOverflow, Busy
}

// Cùng một phép kiểm tra cho cả nút xác nhận và lúc thực sự thanh toán.
// Không tin giá/sản phẩm do UI truyền tới: chỉ chấp nhận đúng dòng của shop đã đăng ký.
public sealed class TradeService
{
    private readonly PlayerWallet wallet;
    private readonly InventoryModel inventory;

    public TradeService(PlayerWallet wallet, InventoryModel inventory)
    {
        this.wallet = wallet;
        this.inventory = inventory;
    }

    public TradeResult Evaluate(ShopDefinition shop, TradeOffer offer, int quantity) =>
        Validate(shop, offer, quantity, out _, out _);

    public TradeResult Execute(ShopDefinition shop, TradeOffer offer, int quantity)
    {
        var result = Validate(shop, offer, quantity, out var strategy, out var total);
        if (result != TradeResult.Success) return result;
        return strategy.Commit(wallet, inventory, offer.item, quantity, total)
            ? TradeResult.Success : TradeResult.Busy;
    }

    private TradeResult Validate(ShopDefinition shop, TradeOffer offer, int quantity,
        out ITradeStrategy strategy, out long total)
    {
        strategy = null;
        total = 0;
        if (quantity <= 0) return TradeResult.InvalidQuantity;
        var registry = InventoryCatalog.Instance;
        if (wallet == null || inventory == null || shop == null || offer == null ||
            offer.item == null || offer.UnitPrice <= 0 || registry == null ||
            registry.shops == null || Array.IndexOf(registry.shops, shop) < 0 ||
            shop.offers == null || Array.IndexOf(shop.offers, offer) < 0 ||
            registry.items == null || Array.IndexOf(registry.items, offer.item) < 0)
            return TradeResult.InvalidOffer;
        if (!inventory.Cursor.IsEmpty) return TradeResult.CursorBusy;

        strategy = offer.direction switch
        {
            TradeDirection.Buy => Buy,
            TradeDirection.Sell => Sell,
            _ => null
        };
        if (strategy == null) return TradeResult.InvalidOffer;

        // Ép kiểu trước khi nhân: tích hai int dương luôn vừa long.
        total = (long)offer.UnitPrice * quantity;
        return strategy.Check(wallet, inventory, offer.item, quantity, total);
    }

    private static readonly ITradeStrategy Buy = new BuyWithCoins();
    private static readonly ITradeStrategy Sell = new SellForCoins();

    private interface ITradeStrategy
    {
        TradeResult Check(PlayerWallet wallet, InventoryModel bag, ItemData item, int count, long total);
        bool Commit(PlayerWallet wallet, InventoryModel bag, ItemData item, int count, long total);
    }

    private sealed class BuyWithCoins : ITradeStrategy
    {
        public TradeResult Check(PlayerWallet wallet, InventoryModel bag, ItemData item, int count, long total)
        {
            if (!wallet.CanAfford(total)) return TradeResult.InsufficientFunds;
            return bag.CanAdd(item, count) ? TradeResult.Success : TradeResult.InventoryFull;
        }

        public bool Commit(PlayerWallet wallet, InventoryModel bag, ItemData item, int count, long total) =>
            wallet.TryExchange(-total, () => bag.TryAddExact(item, count));
    }

    private sealed class SellForCoins : ITradeStrategy
    {
        public TradeResult Check(PlayerWallet wallet, InventoryModel bag, ItemData item, int count, long total)
        {
            if (bag.CountOf(item) < count) return TradeResult.NotEnoughItems;
            return total <= long.MaxValue - wallet.Balance ? TradeResult.Success : TradeResult.BalanceOverflow;
        }

        public bool Commit(PlayerWallet wallet, InventoryModel bag, ItemData item, int count, long total) =>
            wallet.TryExchange(total, () => bag.TryTakeExact(item, count));
    }
}
