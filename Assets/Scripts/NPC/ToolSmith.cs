using UnityEngine;
using Tool = PlayerToolController.ToolType;

[DisallowMultipleComponent]
public sealed class ToolSmith : MonoBehaviour, IInteractable
{
    [SerializeField, Min(1)] private int price = 150;
    internal int Price => price;
    internal event System.Action Unavailable;

    internal void SetTalking(bool talking)
    {
        if (TryGetComponent<NPCWander>(out var wander)) wander.SetTalking(talking);
    }

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && !player.NavigationBlocked &&
        player.gameObject.scene == gameObject.scene;

    public void Interact(PlayerController player)
    {
        if (!CanInteract(player)) return;
        var tools = player.GetComponent<PlayerToolController>();
        var inventory = player.GetComponent<PlayerInventory>();
        if (PlayerToolController.UpgradeBit(tools.CurrentTool) == 0)
        {
            inventory.Notify("Thợ nâng cấp: hãy cầm bình tưới, cúp hoặc rìu.");
            return;
        }
        if (player.TryGetComponent<PlayerInteraction>(out var interaction))
            interaction.RequestSmith(this);
    }

    internal bool TryUpgrade(PlayerToolController tools, PlayerWallet wallet, Tool tool)
    {
        int bit = PlayerToolController.UpgradeBit(tool);
        if (!isActiveAndEnabled || bit == 0 || tools.CurrentTool != tool || tools.IsUpgraded(tool))
            return false;
        return wallet.TryExchange(-price, () =>
        {
            tools.UpgradeMask |= bit;
            return true;
        });
    }

    private void OnDisable() => Unavailable?.Invoke();
}
