// Quản lý cờ sẵn sàng thu hoạch của cây trồng. Khi thu hoạch trúng, xóa cờ và tắt cây trên bản đồ.

using UnityEngine;

public class CropInteraction : CellInteraction
{
    [SerializeField] bool readyToHarvest = true;
    [SerializeField] CropData cropData;
    [SerializeField] ItemData harvestItem;
    [SerializeField, Min(1)] int harvestAmount = 1;

    public override CharacterAnimDriver.Anim Animation => CharacterAnimDriver.Anim.Harvest;
    public override bool Available => base.Available && readyToHarvest;
    public void SetReadyToHarvest(bool ready) => readyToHarvest = ready;

    public override void ApplyImpact()
    {
        readyToHarvest = false;
        var drop = harvestItem != null ? harvestItem : cropData != null ? cropData.harvestItem : PlayerInventory.FindItem("carrot");
        var amount = cropData != null
            ? UnityEngine.Random.Range(cropData.harvestYield.x, cropData.harvestYield.y + 1)
            : harvestAmount;
        PlayerInventory.Add(drop, Mathf.Max(1, amount));
        gameObject.SetActive(false);
    }
}
