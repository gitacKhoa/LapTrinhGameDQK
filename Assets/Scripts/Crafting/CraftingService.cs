using System;

public enum CraftingResult { Success, InvalidRecipe, CursorBusy, MissingIngredients, InventoryFull, Busy }

public sealed class CraftingService
{
    private readonly InventoryModel inventory;
    private readonly InventoryModel preview = new();
    private readonly CraftingBook book;
    private bool committing;

    public CraftingService(InventoryModel inventory, CraftingBook book)
    {
        this.inventory = inventory;
        this.book = book;
    }

    public CraftingResult Evaluate(CraftingRecipe recipe)
    {
        if (inventory == null || book == null || book.recipes == null || recipe == null ||
            Array.IndexOf(book.recipes, recipe) < 0 || recipe.ingredients == null ||
            recipe.ingredients.Length == 0 || !Valid(recipe.output)) return CraftingResult.InvalidRecipe;
        if (!inventory.Cursor.IsEmpty) return CraftingResult.CursorBusy;

        // Trừ lần lượt trên bản sao: các dòng trùng phải đủ tổng số lượng.
        // Ô vừa dùng hết nguyên liệu có thể chứa thành phẩm ngay trong lần chế tạo này.
        preview.CopySlotsFrom(inventory);
        foreach (var input in recipe.ingredients)
        {
            if (!Valid(input)) return CraftingResult.InvalidRecipe;
            if (!preview.TryTakeExact(input.item, input.count)) return CraftingResult.MissingIngredients;
        }
        return preview.TryAddExact(recipe.output.item, recipe.output.count)
            ? CraftingResult.Success : CraftingResult.InventoryFull;
    }

    public CraftingResult Execute(CraftingRecipe recipe)
    {
        if (committing) return CraftingResult.Busy;
        var result = Evaluate(recipe);
        if (result != CraftingResult.Success) return result;

        committing = true;
        try
        {
            inventory.CopySlotsFrom(preview);
            return CraftingResult.Success;
        }
        finally { committing = false; }
    }

    // Không đưa vật phẩm lạ vào túi vì hệ thống lưu tra cứu lại theo ID.
    private static bool Valid(CraftingAmount amount)
    {
        var catalog = InventoryCatalog.Instance;
        return amount.item != null && amount.count > 0 && !string.IsNullOrWhiteSpace(amount.item.id) &&
            catalog != null && catalog.items != null && catalog.GetItem(amount.item.id) == amount.item;
    }
}
