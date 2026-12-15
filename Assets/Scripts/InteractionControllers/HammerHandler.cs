using UnityEngine;

public static class HammerHandler
{
    public static bool CanHit(IDestroyable target) =>
        target is RockInteraction rock && rock != null && rock.CanTakeHit && rock.IsSmall;

    public static void Build(Vector3Int cell)
    {
        // Chờ hệ thống xây dựng: chọn bản vẽ, kiểm tra mặt bằng, trừ nguyên liệu và đặt công trình.
    }
}
