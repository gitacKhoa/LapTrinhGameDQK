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