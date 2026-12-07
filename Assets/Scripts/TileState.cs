// Chứa các cờ trạng thái của một ô đất: đã cày, đã tưới và có object.

using UnityEngine;
[System.Serializable]
public struct TileState
{
    public bool IsTilled;
    public bool IsWet;

    public bool HasCrop;
    public bool HasFertilizer;

    public int FertilizerType;
    public int CropID;
}