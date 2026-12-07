using UnityEngine;

public class HoeHandler
{
    private readonly GridManager gridManager;
    private readonly PlayerAnimationController animationController;

    private const float HOE_DURATION = 0.5f;

    public HoeHandler(
        GridManager gridManager,
        PlayerAnimationController animationController)
    {
        this.gridManager = gridManager;
        this.animationController = animationController;
    }

    public bool Execute(Vector3Int cell)
    {
        if (gridManager == null || animationController == null)
            return false;

        //// Kiểm tra ô đất có thể cày không
        //if (!gridManager.CanTillCell(cell))
        //    return false;

        // Bắt đầu animation cuốc đất
        bool started = animationController.TryPlayAction(
            PlayerAnimationController.Anim.Hoe,
            HOE_DURATION
        );

        if (!started)
            return false;

        // Thay đổi trạng thái ô đất
        gridManager.TillCell(cell);

        return true;
    }
}