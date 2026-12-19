using System.Collections.Generic;
using UnityEngine.UIElements;

internal sealed class HusbandryView : MenuView
{
    private readonly PlayerHusbandry husbandry;
    private readonly VisualElement herd, capture, portrait, locked;
    private readonly Label title, summary, wheat, repair, status;
    private readonly Button confirm;
    private readonly List<Button> rows = new();

    public HusbandryView(VisualElement root, PlayerHusbandry husbandry) : base(root)
    {
        this.husbandry = husbandry;
        herd = root.Q("pen-herd");
        capture = root.Q("pen-capture");
        portrait = root.Q("pen-portrait");
        locked = root.Q("pen-locked");
        title = root.Q<Label>("pen-title");
        summary = root.Q<Label>("pen-summary");
        wheat = root.Q<Label>("capture-wheat");
        repair = root.Q<Label>("pen-repair");
        status = root.Q<Label>("pen-status");
        Listen("husbandry-close", husbandry.Close);
        confirm = Listen("capture-confirm", Capture);
        foreach (Button row in root.Q("herd-rows").Children())
        {
            int index = rows.Count;
            rows.Add(Listen(row, () => Collect(index)));
        }
    }

    public void Refresh()
    {
        SetOpen(husbandry.IsOpen);
        if (!IsOpen) return;

        var target = husbandry.Target;
        bool owned = husbandry.IsRepaired;
        herd.EnableInClassList("is-hidden", !owned || target != null);
        capture.EnableInClassList("is-hidden", target == null);
        locked.EnableInClassList("is-hidden", owned);
        portrait.style.backgroundImage = target == null
            ? new StyleBackground(StyleKeyword.Null) : new StyleBackground(target.Data.portrait);
        status.text = "";
        status.RemoveFromClassList("success");
        if (!owned) repair.text = $"Phí tân trang: {husbandry.RepairPrice} vàng";

        if (target != null)
        {
            var data = target.Data;
            var available = husbandry.FeedCount;
            string feed = data.feedItem.displayName.ToLowerInvariant();
            capture.Q(className: "pen-wheat").style.backgroundImage = new StyleBackground(data.feedItem.icon);
            title.text = $"Bắt {data.displayName.ToLowerInvariant()} về chuồng?";
            string interval = data.ProductIntervalDays == 1 ? "mỗi ngày" : $"mỗi {data.ProductIntervalDays} ngày";
            summary.text = $"{data.product.displayName} × {data.ProductAmount} {interval}";
            wheat.text = $"Cần {data.CaptureCost} {feed}   ·   Trong túi: {available}";
            confirm.SetEnabled(owned && available >= data.CaptureCost);
            if (owned && available < data.CaptureCost)
                status.text = $"Còn thiếu {data.CaptureCost - available} {feed}.";
            return;
        }

        title.text = "Chuồng của ông";
        summary.text = "Chuồng đã hỏng, chưa thể đón vật nuôi.";
        if (owned) ShowHerd();
    }

    private void ShowHerd()
    {
        int total = 0;
        var species = husbandry.Species;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            row.EnableInClassList("is-hidden", i >= species.Length);
            if (i >= species.Length) continue;
            var data = species[i];
            int count = husbandry.Count(data);
            int ready = husbandry.Ready(data);
            total += count;
            row.Q(className: "herd-portrait").style.backgroundImage = new StyleBackground(data.portrait);
            row.Q(className: "herd-icon").style.backgroundImage = new StyleBackground(data.product.icon);
            row.Q<Label>(className: "herd-count").text = $"{count} {data.displayName.ToLowerInvariant()}";
            row.Q<Label>(className: "herd-product").text = $"{data.product.displayName} × {ready}";
            row.Q<Label>(className: "herd-action").text =
                ready > 0 ? "Thu hoạch" : count == 0 ? "Chưa nuôi" :
                data.ProductIntervalDays == 1 ? "Đã thu hôm nay" : "Chưa đến kỳ";
            row.SetEnabled(ready > 0);
        }
        summary.text = total == 0
            ? "Mang thức ăn đến gần vật nuôi để bắt về chuồng."
            : $"Đang nuôi {total} con. Chọn một loài để thu sản phẩm hôm nay.";
    }

    private void Capture()
    {
        if (!IsOpen || husbandry.Target == null || husbandry.TryCapture()) return;
        Refresh();
        if (IsOpen) status.text = "Chưa bắt được. Hãy kiểm tra khoảng cách và thức ăn.";
    }

    private void Collect(int index)
    {
        if (!IsOpen || husbandry.Target != null || !husbandry.IsRepaired) return;
        var data = husbandry.Species[index];
        int amount = husbandry.Collect(data, out int overflow);
        Refresh();
        status.EnableInClassList("success", amount > 0);
        status.text = amount > 0 ? $"Đã thu: {data.product.displayName} × {amount}." : "Chưa thể thu sản phẩm.";
        if (overflow > 0) status.text += $" Túi đầy, {overflow} rơi xuống đất.";
    }
}
