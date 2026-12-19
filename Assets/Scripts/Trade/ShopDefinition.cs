using System;
using UnityEngine;

// Hướng tính từ phía người chơi: Buy nhận hàng, Sell giao hàng.
public enum TradeDirection { Buy, Sell }

[Serializable]
public sealed class TradeOffer
{
    public ItemData item;
    public TradeDirection direction;
    [Min(0), Tooltip("0: lấy giá mua/bán từ ItemData. Giá cuối phải lớn hơn 0.")]
    public int priceOverride;

    public int UnitPrice => priceOverride != 0 || item == null
        ? priceOverride : direction == TradeDirection.Buy ? item.buyPrice : item.sellPrice;
}

[CreateAssetMenu(menuName = "Living Farm/Shop", fileName = "Shop_")]
public sealed class ShopDefinition : ScriptableObject
{
    public string displayName;
    [TextArea] public string greeting;
    [SerializeField] private bool offersPenRepair;
    public bool OffersPenRepair => offersPenRepair;
    public TradeOffer[] offers = Array.Empty<TradeOffer>();
}
