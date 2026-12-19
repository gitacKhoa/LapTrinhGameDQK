using UnityEngine;

// Kết quả của play cho biết đã bắt đầu động tác; chỉ impact trả về true mới tính công.
public delegate bool PlayToolAction(PlayerAnimationController.Anim motion, System.Func<bool> impact);

public class CellInteraction
{
    private readonly HoeHandler hoeHandler;
    private readonly WateringHandler wateringHandler;
    private readonly CropHandler cropHandler;

    public CellInteraction(GridManager gridManager, PlayerInventory inventory, JournalEvents events = null,
        PlayerAudio audio = null)
    {
        hoeHandler = new HoeHandler(gridManager, events, audio);
        wateringHandler = new WateringHandler(gridManager, events, audio);
        cropHandler = new CropHandler(gridManager, inventory, events, audio);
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
