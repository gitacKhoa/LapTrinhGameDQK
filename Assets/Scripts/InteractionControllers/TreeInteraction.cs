using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TreeController))]
public class TreeInteraction : MonoBehaviour, IDestroyable
{
    [SerializeField, Min(0f)] private float chopDuration = 0.5f;
    private TreeController tree;

    private void Awake() => tree = GetComponent<TreeController>();

    public bool CanDestroy(PlayerController player)
    {
        return isActiveAndEnabled && tree != null && tree.isActiveAndEnabled &&
            !tree.IsDepleted && player != null && player.isActiveAndEnabled && !player.IsBusy &&
            player.TryGetComponent<PlayerToolController>(out var tools) &&
            tools.CurrentTool == PlayerToolController.ToolType.Axe;
    }

    public void Destroy(PlayerController player)
    {
        if (!CanDestroy(player)) return;
        var animation = player.GetComponentInChildren<PlayerAnimationController>();
        if (animation == null || !animation.TryPlayAction(PlayerAnimationController.Anim.Chop, chopDuration))
            return;
        tree.Chop();
    }
}
