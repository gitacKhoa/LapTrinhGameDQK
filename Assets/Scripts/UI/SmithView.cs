using System;
using UnityEngine.UIElements;
using Tool = PlayerToolController.ToolType;

internal sealed class SmithView : MenuView
{
    private readonly PlayerToolController tools;
    private readonly PlayerWallet wallet;
    private readonly Action close;
    private readonly Label balance, state;
    private readonly Button confirm;
    private ToolSmith smith;
    private Tool tool;

    internal SmithView(VisualElement root, PlayerToolController tools, PlayerWallet wallet, Action close)
        : base(root)
    {
        this.tools = tools;
        this.wallet = wallet;
        this.close = close;
        balance = root.Q<Label>("smith-balance");
        state = root.Q<Label>("smith-state");
        confirm = Listen("smith-confirm", Upgrade);
        Listen("smith-close", close);
    }

    internal void Open(ToolSmith npc, ItemData item)
    {
        smith = npc;
        tool = tools.CurrentTool;
        smith.Unavailable += close;
        smith.SetTalking(true);
        Root.Q("smith-icon").style.backgroundImage = new StyleBackground(item.icon);
        Root.Q<Label>("smith-tool").text = item.displayName;
        Root.Q<Label>("smith-effect").text = tool switch
        {
            Tool.WateringCan => "Phạm vi tưới: 1 ô → vùng 3×3",
            Tool.Axe => "Lực chặt: bình thường → gấp đôi",
            _ => "Lực khai thác: bình thường → gấp đôi"
        };
        Root.Q<Label>("smith-price").text = $"Giá nâng cấp: {npc.Price} xu";
        SetOpen(true);
        Refresh();
    }

    private void Upgrade()
    {
        if (!IsOpen || smith == null) return;
        smith.TryUpgrade(tools, wallet, tool);
        Refresh();
    }

    internal void Refresh()
    {
        if (!IsOpen || smith == null) return;
        bool upgraded = tools.IsUpgraded(tool);
        long missing = Math.Max(0L, smith.Price - wallet.Balance);
        balance.text = $"Số dư: {wallet.Balance} xu";
        state.text = upgraded ? "Trạng thái: Đã nâng cấp" :
            missing > 0 ? $"Còn thiếu {missing} xu" : "Trạng thái: Chưa nâng cấp";
        confirm.text = upgraded ? "Đã nâng cấp" : "Nâng cấp";
        confirm.SetEnabled(!upgraded && missing == 0 && tools.CurrentTool == tool);
    }

    internal void Close()
    {
        if (smith != null)
        {
            smith.Unavailable -= close;
            smith.SetTalking(false);
            smith = null;
        }
        Hide();
    }

    public override void Dispose()
    {
        Close();
        base.Dispose();
    }
}
