// Xử lý khai thác đá bằng animation Mine, đếm số cú đào còn lại và tắt tảng đá khi đã khai thác hết.

using UnityEngine;

public class RockInteraction : CellInteraction
{
    [SerializeField, Min(1)] int hitsRemaining = 3;
    [SerializeField] ItemData dropItem;
    [SerializeField, Min(1)] int dropAmount = 1;
    public override CharacterAnimDriver.Anim Animation => CharacterAnimDriver.Anim.Mine;

    public override void ApplyImpact()
    {
        if (--hitsRemaining <= 0)
        {
            var drop = dropItem != null ? dropItem : PlayerInventory.FindItem("stone");
            PlayerInventory.Add(drop, dropAmount);
            gameObject.SetActive(false);
        }
    }
}
