// Quản lý cờ sẵn sàng thu hoạch của cây trồng. Khi thu hoạch trúng, xóa cờ và tắt cây trên bản đồ.

using UnityEngine;

public class CropInteraction : CellInteraction
{
    [SerializeField] bool readyToHarvest = true;

    public override CharacterAnimDriver.Anim Animation => CharacterAnimDriver.Anim.Harvest;
    public override bool Available => base.Available && readyToHarvest;
    public void SetReadyToHarvest(bool ready) => readyToHarvest = ready;

    public override void ApplyImpact()
    {
        readyToHarvest = false;
        gameObject.SetActive(false);
    }
}
