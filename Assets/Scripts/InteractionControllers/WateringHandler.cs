using UnityEngine;

public class WateringHandler
{
    private readonly GridManager gridManager;
    private readonly PlayerAnimationController animationController;

    private const float WATERING_DURATION = 0.5f;

    public WateringHandler(
        GridManager gridManager,
        PlayerAnimationController playerAnimator)
    {
        this.gridManager = gridManager;
        this.animationController = playerAnimator;
    }

    public bool Execute(Vector3Int cell)
    {
        if (gridManager == null || animationController == null)
            return false;

        if (!gridManager.CanWater(cell))
            return false;

        // Bắt đầu animation tưới nước
        bool started = animationController.TryPlayAction(
            PlayerAnimationController.Anim.Water,
            WATERING_DURATION
        );

        if (!started)
            return false;

        // Cập nhật trạng thái đất
        return gridManager.WaterTilledCell(cell);
    }
}
