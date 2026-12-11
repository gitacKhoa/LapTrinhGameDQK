using UnityEngine;

public class CellInteraction
{
    private readonly HoeHandler hoeHandler;
    private readonly WateringHandler wateringHandler;
    public CellInteraction(GridManager gridManager, PlayerAnimationController animationController)
    {
        hoeHandler = new HoeHandler(gridManager, animationController);
        wateringHandler = new WateringHandler(gridManager, animationController);
    }

    public bool Interact(
        Vector3Int cell,
        PlayerToolController.ToolType tool)
    {
        switch (tool)
        {
            case PlayerToolController.ToolType.Hoe:
                return hoeHandler.Execute(cell);

            case PlayerToolController.ToolType.WateringCan:
                return wateringHandler.Execute(cell);
        }

        return false;
    }
}
