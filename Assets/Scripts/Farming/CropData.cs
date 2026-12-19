// Định nghĩa giống cây trồng, mùa vụ, thời gian lớn, sản lượng và tái sinh. Chọn sprite theo tuổi cây và
// tình trạng héo.

using System;
using UnityEngine;

[Flags] public enum Season { None = 0, Spring = 1, Summer = 2, Autumn = 4, Winter = 8 }

[CreateAssetMenu(menuName = "Living Farm/Crop Data", fileName = "Crop_")]
public class CropData : ScriptableObject
{
    public string id;
    public string displayName;
    public ItemData seedItem;
    public ItemData harvestItem;
    public Season growSeasons = Season.Spring;

    [Header("Sinh trưởng")]
    [Tooltip("Số ngày của từng giai đoạn trước khi có thể thu hoạch.")]
    public int[] daysPerStage = { 1, 1, 2, 2 };
    public bool regrows;
    [Min(1)] public int regrowDays = 3;
    public Vector2Int harvestYield = new Vector2Int(1, 1);

    [Header("Mỗi giai đoạn một sprite, thêm một sprite khi chín")]
    public Sprite[] stageSprites = new Sprite[5];
    public Sprite wiltedSprite;

    public int TotalDaysToReady { get { int t = 0; foreach (var d in daysPerStage) t += d; return t; } }

    public Sprite GetSprite(int daysGrown, bool wilted)
    {
        if (wilted) return wiltedSprite;
        int stage = 0, acc = 0;
        for (; stage < daysPerStage.Length; stage++)
        {
            acc += daysPerStage[stage];
            if (daysGrown < acc) break;
        }
        return stageSprites[Mathf.Min(stage, stageSprites.Length - 1)];
    }

    void OnValidate()
    {
        if (daysPerStage == null) daysPerStage = Array.Empty<int>();
        for (int i = 0; i < daysPerStage.Length; i++)
            daysPerStage[i] = Mathf.Max(1, daysPerStage[i]);
        int required = daysPerStage.Length + 1;
        if (stageSprites == null || stageSprites.Length < required) Array.Resize(ref stageSprites, required);
    }
}
