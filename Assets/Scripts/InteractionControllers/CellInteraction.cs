using UnityEngine;

public class CellInteraction
{
    private readonly HoeHandler hoeHandler;
    private readonly WateringHandler wateringHandler;
    private readonly CropHandler cropHandler;

    public CellInteraction(GridManager gridManager, PlayerAnimationController animationController,
        PlayerInventory inventory, JournalEvents events = null)
    {
        hoeHandler = new HoeHandler(gridManager, animationController, events);
        wateringHandler = new WateringHandler(gridManager, animationController, events);
        cropHandler = new CropHandler(gridManager, animationController, inventory, events);
    }

    public bool Interact(
        Vector3Int cell,
        PlayerToolController.ToolType tool)
    {
        // A watering can can maintain a ripe plant without picking it.
        if (tool == PlayerToolController.ToolType.WateringCan) return wateringHandler.Execute(cell);
        if (cropHandler.Execute(cell)) return true;
        switch (tool)
        {
            case PlayerToolController.ToolType.Hoe:
                return hoeHandler.Execute(cell);

            case PlayerToolController.ToolType.Hammer:
                HammerHandler.Build(cell);
                break;
        }

        return false;
    }
}
