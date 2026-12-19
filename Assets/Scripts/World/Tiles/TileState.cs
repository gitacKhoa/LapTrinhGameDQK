// Trạng thái của một ô; dữ liệu giống cây dùng chung, tuổi và độ ẩm riêng từng ô.
[System.Serializable]
public struct TileState
{
    internal const int DefaultWateredGrowth = 1;
    internal const int DefaultFertilizerBonus = 1;
    internal const int DefaultDryDaysUntilWilt = 2;

    public bool IsTilled;
    public bool IsWet;
    public int DryDays;
    // Gieo trên luống đã khô không được làm mới tuổi luống hay tính ngày khô trước đó cho cây.
    internal int DryDaysAtSowing;
    public CropData Crop;
    public int DaysGrown;
    public bool HasFertilizer;

    public bool HasCrop => Crop != null;
    public bool IsWilted { get; private set; }
    public bool IsReady => HasCrop && !IsWilted && DaysGrown >= Crop.TotalDaysToReady;

    internal void RefreshMoisture(int dryDaysUntilWilt)
    {
        if (IsWet) DryDays = 0;
        if (!HasCrop || DryDays == 0) DryDaysAtSowing = 0;
        IsWilted = HasCrop && DryDays - DryDaysAtSowing >= dryDaysUntilWilt;
    }

    public void AdvanceDay(int dryDaysUntilRemoval)
    {
        AdvanceDay(dryDaysUntilRemoval, DefaultWateredGrowth, DefaultFertilizerBonus);
        RefreshMoisture(DefaultDryDaysUntilWilt);
    }

    internal void AdvanceDay(int dryDaysUntilRemoval, int growthPerWateredDay, int fertilizerGrowthBonus)
    {
        if (!IsWet)
        {
            if (++DryDays >= dryDaysUntilRemoval) this = default;
            return;
        }

        IsWet = false;
        DryDays = 0;
        if (!HasCrop || DaysGrown >= Crop.TotalDaysToReady) return;
        long growth = (long)growthPerWateredDay + (HasFertilizer ? fertilizerGrowthBonus : 0);
        DaysGrown = (int)System.Math.Min(Crop.TotalDaysToReady, DaysGrown + growth);
        HasFertilizer = false;
    }
}
