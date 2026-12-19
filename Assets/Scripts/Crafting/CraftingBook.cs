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
    [SerializeField, Min(0)] private int staminaCost = 2;
    internal int StaminaCost => staminaCost;
    public CraftingAmount[] ingredients = Array.Empty<CraftingAmount>();
    public CraftingAmount output;
}

[CreateAssetMenu(menuName = "Living Farm/Crafting Book", fileName = "CraftingBook")]
public sealed class CraftingBook : ScriptableObject
{
    public CraftingRecipe[] recipes = Array.Empty<CraftingRecipe>();
}
