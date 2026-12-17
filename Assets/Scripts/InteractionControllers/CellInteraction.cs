using UnityEngine;

// Người gọi giữ điểm bấm và kiểm tra lại tầm với trước khi thực thi tác động.
public delegate bool PlayToolAction(PlayerAnimationController.Anim motion, System.Action impact);

public class CellInteraction
{
    private readonly HoeHandler hoeHandler;
    private readonly WateringHandler wateringHandler;
    private readonly CropHandler cropHandler;

    public CellInteraction(GridManager gridManager, PlayerInventory inventory, JournalEvents events = null)
    {
        hoeHandler = new HoeHandler(gridManager, events);
        wateringHandler = new WateringHandler(gridManager, events);
        cropHandler = new CropHandler(gridManager, inventory, events);
    }

    public bool Interact(
        Vector3Int cell,
        PlayerToolController.ToolType tool, PlayToolAction play)
    {
        // A watering can can maintain a ripe plant without picking it.
        if (tool == PlayerToolController.ToolType.WateringCan) return wateringHandler.Execute(cell, play);
        if (cropHandler.Execute(cell, play)) return true;
        switch (tool)
        {
            case PlayerToolController.ToolType.Hoe:
                return hoeHandler.Execute(cell, play);

            case PlayerToolController.ToolType.Hammer:
                HammerHandler.Build(cell);
                break;
        }

        return false;
    }
}
