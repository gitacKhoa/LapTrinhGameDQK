using System;

public enum FarmAction { Till, Sow, Water, Fertilize, Harvest, BuildBridge }
public enum HusbandryAction { Repair, Capture, Collect }

// Mỗi kênh chỉ thuộc một người chơi, không giữ tham chiếu static sang scene cũ.
public sealed class JournalEvents
{
    public event Action<JournalEvent> Recorded;

    public void Farm(FarmAction action, ItemData item = null) =>
        Recorded?.Invoke(new JournalEvent(farm: action, item: item));

    public void Husbandry(HusbandryAction action) =>
        Recorded?.Invoke(new JournalEvent(husbandry: action));

    public void Interact(JournalTarget target)
    {
        if (target != null) Recorded?.Invoke(new JournalEvent(interaction: target));
    }

    public void Explore(JournalTarget area)
    {
        if (area != null) Recorded?.Invoke(new JournalEvent(area: area));
    }

    // TODO: phát sự kiện chế biến/nấu ăn, nâng cấp công cụ sau khi trừ nguyên liệu thành công.
    // TODO: nhận mốc đổi mùa từ lịch để kích hoạt chuỗi sự kiện theo mùa.
}

public readonly struct JournalEvent
{
    public readonly FarmAction? Farm;
    public readonly HusbandryAction? Husbandry;
    public readonly ItemData Item;
    public readonly JournalTarget Interaction;
    public readonly JournalTarget Area;

    internal JournalEvent(FarmAction? farm = null, ItemData item = null,
        JournalTarget interaction = null, JournalTarget area = null, HusbandryAction? husbandry = null)
    {
        Farm = farm;
        Husbandry = husbandry;
        Item = item;
        Interaction = interaction;
        Area = area;
    }
}
