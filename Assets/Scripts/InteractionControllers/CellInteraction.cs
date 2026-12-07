using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Tilemaps;

public class CellInteraction
{
    private HoeHandler hoeHandler;
    private WateringHandler wateringHandler;
    private PlayerAnimationController animationController;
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
