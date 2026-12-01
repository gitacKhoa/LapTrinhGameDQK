// Chứa các cờ trạng thái của một ô đất: đã cày, đã tưới và có object.

using UnityEngine;

public struct TileState
{
    public bool IsTilled;
    public bool IsWet;
    public bool HasObject;
}