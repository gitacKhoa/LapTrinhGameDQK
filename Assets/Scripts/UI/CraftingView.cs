using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Dùng một trang cho mọi công thức. Số dòng nguyên liệu không bị giới hạn bởi bố cục.
internal sealed class CraftingView : MenuView
{
    private readonly InventoryModel inventory;
    private readonly CraftingService service;
    private readonly Action<CraftingRecipe> crafted;
    private readonly CraftingRecipe[] recipes;
    private readonly Button previous, next, make;
    private readonly Label status, names, counts, title, owned;
    private readonly VisualElement icon;
    private readonly ScrollView scroll;
    private int index;
    private bool interactionEnabled = true;
    private CraftingRecipe Current => recipes.Length == 0 ? null : recipes[index];

    public CraftingView(VisualElement root, CraftingBook book, InventoryModel inventory, Action<CraftingRecipe> crafted, Action back) : base(root)
    {
        this.crafted = crafted;
        this.inventory = inventory;
        service = new CraftingService(inventory, book);
        recipes = book.recipes ?? Array.Empty<CraftingRecipe>();
        icon = root.Q("recipe-icon");
        title = root.Q<Label>("recipe-title");
        owned = root.Q<Label>("recipe-owned");
        names = root.Q<Label>("ingredient-names");
        counts = root.Q<Label>("ingredient-counts");
        status = root.Q<Label>("craft-result");
        scroll = root.Q<ScrollView>("ingredient-scroll");
        previous = Listen("recipe-previous", () => Select(index - 1));
        next = Listen("recipe-next", () => Select(index + 1));
        Listen("craft-back", back);
        make = Listen("make", Craft);
        inventory.Changed += Refresh;
    }

    public void Open()
    {
        if (!interactionEnabled) return;
        SetOpen(true);
        Select(index);
    }

    public void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;
        if (!enabled) make.SetEnabled(false);
        else Refresh();
    }

    private void Select(int value)
    {
        index = Mathf.Clamp(value, 0, Mathf.Max(0, recipes.Length - 1));
        previous.SetEnabled(index > 0);
        next.SetEnabled(index + 1 < recipes.Length);
        scroll.scrollOffset = Vector2.zero;
        Refresh();
    }

    private void Refresh()
    {
        if (!IsOpen || !interactionEnabled) return;
        var recipe = Current;
        var result = service.Evaluate(recipe);
        make.SetEnabled(result == CraftingResult.Success);
        status.RemoveFromClassList("success");
        status.text = result switch
        {
            CraftingResult.Success => "",
            CraftingResult.MissingIngredients => "Chưa đủ nguyên liệu.",
            CraftingResult.InventoryFull => "Túi không đủ chỗ.",
            CraftingResult.CursorBusy => "Hãy cất vật phẩm đang cầm.",
            _ => "Công thức không hợp lệ."
        };

        var item = recipe?.output.item;
        icon.style.backgroundImage = new StyleBackground(item != null ? item.icon : null);
        title.text = item != null ? $"{item.displayName} × {recipe.output.count}" : "";
        owned.text = item != null ? $"Trong túi: {inventory.CountOf(item)}" : "";
        names.text = counts.text = "";
        if (recipe?.ingredients == null) return;

        var totals = new Dictionary<ItemData, long>();
        foreach (var part in recipe.ingredients)
        {
            if (part.item == null) continue;
            totals.TryGetValue(part.item, out long count);
            totals[part.item] = count + part.count;
        }
        foreach (var part in totals)
        {
            string separator = names.text.Length > 0 ? "\n" : "";
            names.text += separator + part.Key.displayName;
            counts.text += $"{separator}{inventory.CountOf(part.Key)} / {part.Value}";
        }
    }

    private void Craft()
    {
        if (!IsOpen || !interactionEnabled) return;
        if (service.Execute(Current) != CraftingResult.Success) { Refresh(); return; }
        var output = Current.output;
        status.AddToClassList("success");
        status.text = $"Đã làm {output.count} × {output.item.displayName}.";
        crafted(Current);
    }

    public override void Dispose()
    {
        inventory.Changed -= Refresh;
        base.Dispose();
    }
}
