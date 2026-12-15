// Trạng thái của một ô; dữ liệu giống cây dùng chung, tuổi và độ ẩm riêng từng ô.
[System.Serializable]
public struct TileState
{
    public bool IsTilled;
    public bool IsWet;
    public int DryDays;
    public CropData Crop;
    public int DaysGrown;
    public bool HasFertilizer;

    public bool HasCrop => Crop != null;
    public bool IsWilted => HasCrop && DryDays > 0;
    public bool IsReady => HasCrop && !IsWilted && DaysGrown >= Crop.TotalDaysToReady;

    public void AdvanceDay(int dryDaysUntilRemoval)
    {
        if (!IsWet)
        {
            if (++DryDays >= dryDaysUntilRemoval) this = default;
            return;
        }

        IsWet = false;
        DryDays = 0;
        if (!HasCrop || IsReady) return;
        DaysGrown = System.Math.Min(Crop.TotalDaysToReady, DaysGrown + (HasFertilizer ? 2 : 1));
        HasFertilizer = false;
    }
}
