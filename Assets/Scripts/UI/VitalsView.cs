using UnityEngine.UIElements;

internal sealed class VitalsView
{
    private readonly VisualElement healthFill, staminaFill, warning;
    private readonly Label healthValue, staminaValue;

    public VitalsView(VisualElement screen)
    {
        healthFill = screen.Q("health-fill");
        staminaFill = screen.Q("stamina-fill");
        healthValue = screen.Q<Label>("health-value");
        staminaValue = screen.Q<Label>("stamina-value");
        warning = screen.Q("stamina-warning");
    }

    public void ShowHealth(float current, float max) => ShowMeter(healthFill, healthValue, current, max);

    public void ShowStamina(PlayerData vitals)
    {
        ShowMeter(staminaFill, staminaValue, vitals.CurrentStamina, vitals.MaxStamina);
        staminaFill.EnableInClassList("tired", vitals.IsTired);
        warning.EnableInClassList("is-hidden", !vitals.IsTired && !vitals.IsExhausted);
    }

    private static void ShowMeter(VisualElement fill, Label value, float current, float max)
    {
        fill.style.width = Length.Percent(100f * (current / max));
        value.text = $"{current:0.##}/{max:0.##}";
    }
}
