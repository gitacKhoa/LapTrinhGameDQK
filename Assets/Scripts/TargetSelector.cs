using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class TargetSelector : MonoBehaviour
{
    [SerializeField] private SpriteRenderer highlight;
    [SerializeField] private Sprite inRangeSprite;
    [SerializeField] private Sprite outOfRangeSprite;
    private PlayerInteraction player;

    // Start_Base đã đặt sẵn prefab; các scene còn lại dùng chính prefab đó dưới Player.
    internal static void Attach(PlayerInteraction owner, TargetSelector prefab)
    {
        foreach (var root in owner.gameObject.scene.GetRootGameObjects())
        {
            var selector = root.GetComponentInChildren<TargetSelector>();
            if (selector == null || selector.player != null) continue;
            selector.player = owner;
            return;
        }
        if (prefab != null) Instantiate(prefab, owner.transform).player = owner;
    }

    private void OnDisable()
    {
        if (highlight != null) highlight.enabled = false;
    }

    private void LateUpdate()
    {
        if (highlight == null) return;
        if (player == null || Mouse.current == null ||
            !player.TryPreview(Mouse.current.position.ReadValue(), out var center, out var inRange))
        {
            highlight.enabled = false;
            return;
        }
        transform.position = center;
        highlight.sprite = inRange ? inRangeSprite : outOfRangeSprite;
        highlight.enabled = true;
    }
}
