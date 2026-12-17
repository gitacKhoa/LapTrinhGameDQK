using UnityEngine;

// Nội dung thay đổi theo trạng thái. Nhãn tĩnh được chỉnh riêng trong UI Builder.
[CreateAssetMenu(menuName = "Living Farm/Menu Text")]
public sealed class MenuText : ScriptableObject
{
    public string letter, inProgress, completed;
    public string purchased, sold, invalidOffer, invalidCount, heldItem, noFunds, noSpace, noItems, overflow, busy;

    public string Message(TradeResult result, TradeDirection direction) => result switch
    {
        TradeResult.Success => direction == TradeDirection.Buy ? purchased : sold,
        TradeResult.InvalidQuantity => invalidCount,
        TradeResult.CursorBusy => heldItem,
        TradeResult.InsufficientFunds => noFunds,
        TradeResult.InventoryFull => noSpace,
        TradeResult.NotEnoughItems => noItems,
        TradeResult.BalanceOverflow => overflow,
        TradeResult.Busy => busy,
        _ => invalidOffer
    };
}
