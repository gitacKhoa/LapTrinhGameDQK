using UnityEngine;
using Tool = PlayerToolController.ToolType;

[DisallowMultipleComponent]
public sealed class ToolSmith : MonoBehaviour, IInteractable
{
    [SerializeField, Min(1)] private int price = 150;
    private const float ConfirmationSeconds = 6f;
    private PlayerController customer;
    private Tool quotedTool;
    private float expires;

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && !player.NavigationBlocked &&
        player.gameObject.scene == gameObject.scene;

    public void Interact(PlayerController player)
    {
        if (!CanInteract(player)) return;
        var tools = player.GetComponent<PlayerToolController>();
        var inventory = player.GetComponent<PlayerInventory>();
        var wallet = player.GetComponent<PlayerWallet>();
        var tool = tools.CurrentTool;
        int bit = PlayerToolController.UpgradeBit(tool);
        if (bit == 0 || tools.IsUpgraded(tool))
        {
            customer = null;
            inventory.Notify(bit == 0 ? "Thợ nâng cấp: hãy cầm bình tưới, cúp hoặc rìu." : "Công cụ này đã nâng cấp.");
            return;
        }
        if (customer != player || quotedTool != tool || Time.unscaledTime > expires)
        {
            customer = player;
            quotedTool = tool;
            expires = Time.unscaledTime + ConfirmationSeconds;
            string effect = tool == Tool.WateringCan ? "tưới 3×3" : "gấp đôi lực đánh";
            inventory.Notify($"Nâng cấp: {effect}, {price} xu. Nhấp phải lần nữa để đồng ý.");
            return;
        }
        customer = null;
        bool upgraded = wallet.TryExchange(-price, () =>
        {
            tools.UpgradeMask |= bit;
            return true;
        });
        inventory.Notify(upgraded ? "Đã nâng cấp công cụ!" : "Không đủ xu hoặc ví đang bận.");
    }

    private void OnDisable() => customer = null;
}
