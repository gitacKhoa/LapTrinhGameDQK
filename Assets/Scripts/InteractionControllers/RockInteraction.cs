// Xử lý khai thác đá bằng animation Mine, đếm số cú đào còn lại và tắt tảng đá khi đã khai thác hết.

using UnityEngine;

public class RockInteraction : CellInteraction
{
    [SerializeField, Min(1)] int hitsRemaining = 3;
    public override CharacterAnimDriver.Anim Animation => CharacterAnimDriver.Anim.Mine;

    public override void ApplyImpact()
    {
        if (--hitsRemaining <= 0)
            gameObject.SetActive(false);
    }
}
