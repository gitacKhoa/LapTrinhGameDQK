using System;
using Core;
using UnityEngine.UIElements;

internal sealed class HomeView : MenuView
{
    private readonly VisualElement actions, sleep;
    private readonly CraftingView crafting;
    private readonly TimeManager clock;
    private readonly Action exit;
    private readonly Button bed, smallBed, workbench;

    public HomeView(VisualElement document, CraftingBook book, InventoryModel inventory, TimeManager clock,
        Action exit) : base(document.Q("interior"))
    {
        this.clock = clock;
        this.exit = exit;
        actions = Root.Q("home-actions");
        sleep = Root.Q("home-sleep");
        crafting = new CraftingView(Root.Q("home-crafting"), book, inventory, Back);
        Root.Q<Label>("home-day").text = $"Ngày {clock.Day}";
        Root.Q<Label>("home-time").text = clock.GetFormattedTime();
        Root.Q<Label>("wake-time").text = $"Thức dậy lúc {TimeManager.DayStartHour:00}:00, ngày {clock.Day + 1}.";
        bed = Listen("bed", SleepPrompt);
        smallBed = Listen("small-bed", SleepPrompt);
        workbench = Listen("workbench", Craft);
        Listen("open-craft", Craft);
        Listen("open-sleep", SleepPrompt);
        Listen("leave-home", exit);
        Listen("sleep-back", Back);
        Listen("sleep-confirm", Sleep);
        SetOpen(true);
    }

    private void Craft()
    {
        ShowActions(false);
        crafting.Open();
    }

    private void SleepPrompt()
    {
        ShowActions(false);
        sleep.RemoveFromClassList("is-hidden");
    }

    private void ShowActions(bool show)
    {
        actions.EnableInClassList("is-hidden", !show);
        bed.SetEnabled(show);
        smallBed.SetEnabled(show);
        workbench.SetEnabled(show);
    }

    private void Sleep()
    {
        if (!IsOpen || sleep.ClassListContains("is-hidden")) return;
        // Đóng xác nhận trước khi phát sự kiện sang ngày; không gọi AdvanceDay hay lưu lần hai.
        exit();
        clock.EndDay();
    }

    public void Back()
    {
        if (!actions.ClassListContains("is-hidden")) { exit(); return; }
        crafting.Hide();
        sleep.AddToClassList("is-hidden");
        ShowActions(true);
    }

    public override void Dispose()
    {
        crafting.Dispose();
        base.Dispose();
    }
}
