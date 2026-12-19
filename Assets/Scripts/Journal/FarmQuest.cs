using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Journal/Farm Quest")]
public sealed class FarmQuest : JournalQuest
{
    public override JournalLine Line => JournalLine.Farming;
    public FarmAction action;
    [Tooltip("Bỏ trống: mọi loại. Gieo/tưới: chọn hạt giống; bón: phân; thu hoạch: nông sản.")]
    public ItemData item;

    public override bool Matches(in JournalEvent signal) =>
        signal.Farm == action && (item == null || signal.Item == item);
}
