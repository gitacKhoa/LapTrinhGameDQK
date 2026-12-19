using System;
using Core;
using UnityEngine.UIElements;

internal sealed class HomeView : MenuView
{
    private readonly VisualElement actions, sleep;
    private readonly CraftingView crafting;
    private readonly PlayerData vitals;
    private readonly Label stamina;
    private readonly Action confirmSleep;
    private readonly Action exit;
    private readonly Button bed, smallBed, workbench, craft, leave;

    public HomeView(VisualElement document, CraftingBook book, InventoryModel inventory, TimeManager clock,
        PlayerData vitals, Action<CraftingRecipe> crafted, Action confirmSleep, Action exit) : base(document.Q("interior"))
    {
        this.vitals = vitals;
        this.confirmSleep = confirmSleep;
        this.exit = exit;
        actions = Root.Q("home-actions");
        sleep = Root.Q("home-sleep");
        stamina = Root.Q<Label>("home-stamina");
        crafting = new CraftingView(Root.Q("home-crafting"), book, inventory, crafted, Back);
        Root.Q<Label>("home-day").text = $"Ngày {clock.Day}";
        Root.Q<Label>("home-time").text = clock.GetFormattedTime();
        Root.Q<Label>("wake-time").text = $"Thức dậy lúc {clock.WakeHour:00}:00, ngày {clock.Day + 1}.";
        bed = Listen("bed", SleepPrompt);
        smallBed = Listen("small-bed", SleepPrompt);
        workbench = Listen("workbench", Craft);
        craft = Listen("open-craft", Craft);
        Listen("open-sleep", SleepPrompt);
        leave = Listen("leave-home", exit);
        Listen("sleep-back", Back);
        Listen("sleep-confirm", Sleep);
        vitals.StaminaChanged += ShowStamina;
        ShowStamina(vitals.CurrentStamina, vitals.MaxStamina);
        SetOpen(true);
    }

    private void ShowStamina(float current, float max)
    {
        string warning = vitals.IsTired ? " · Sắp kiệt sức!" : "";
        stamina.text = $"Thể lực: {current:0.##}/{max:0.##}{warning}";
        stamina.EnableInClassList("tired", vitals.IsTired || vitals.IsExhausted);
        crafting.SetInteractionEnabled(!vitals.IsExhausted);
        if (!vitals.IsExhausted) return;

        // Chỉ giữ lại phần xác nhận ngủ; ẩn hoặc disable mọi lối khác vào menu/crafting.
        craft.SetEnabled(false);
        leave.SetEnabled(false);
        crafting.Hide();
        Root.Q<Label>("sleep-title").text = "Đã hết thể lực";
        Root.Q("sleep-back").AddToClassList("is-hidden");
        SleepPrompt();
    }

    private void Craft()
    {
        if (vitals.IsExhausted) return;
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
        confirmSleep();
    }

    public void Back()
    {
        if (vitals.IsExhausted) return;
        craft.SetEnabled(true);
        leave.SetEnabled(true);
        if (!actions.ClassListContains("is-hidden")) { exit(); return; }
        crafting.Hide();
        sleep.AddToClassList("is-hidden");
        ShowActions(true);
    }

    public override void Dispose()
    {
        vitals.StaminaChanged -= ShowStamina;
        crafting.Dispose();
        base.Dispose();
    }
}
