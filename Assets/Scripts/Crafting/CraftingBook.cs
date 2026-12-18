using System;
using UnityEngine;

[Serializable]
public struct CraftingAmount
{
    public ItemData item;
    [Min(1)] public int count;
}

[Serializable]
public sealed class CraftingRecipe
{
    public CraftingAmount[] ingredients = Array.Empty<CraftingAmount>();
    public CraftingAmount output;
}

[CreateAssetMenu(menuName = "Living Farm/Crafting Book", fileName = "CraftingBook")]
public sealed class CraftingBook : ScriptableObject
{
    public CraftingRecipe[] recipes = Array.Empty<CraftingRecipe>();
}
