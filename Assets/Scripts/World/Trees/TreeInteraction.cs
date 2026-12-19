using UnityEngine;

// Sát thương do công cụ truyền vào tại khung hình tác động.
[DisallowMultipleComponent, RequireComponent(typeof(TreeController))]
public sealed class TreeInteraction : MonoBehaviour, IDestroyable, ISavedResource
{
    private TreeController tree;
    private TreeVisual visual;

    public bool CanTakeHit => this != null && isActiveAndEnabled && tree != null &&
        tree.isActiveAndEnabled && !tree.IsDepleted;

    int ISavedResource.InitialHealth => tree != null ? tree.InitialHealth : 0;
    int ISavedResource.Health => tree.currentHealth;

    void ISavedResource.RestoreHealth(int health)
    {
        if (visual != null) visual.ResetPose();
        tree.RestoreHealth(health);
        gameObject.SetActive(!tree.IsDepleted);
    }

    private void Awake()
    {
        tree = GetComponent<TreeController>();
        TryGetComponent(out visual);
    }

    public void ApplyHit(int damage)
    {
        if (damage <= 0 || !CanTakeHit) return;
        tree.TakeDamage(damage);
        bool animate = Application.isPlaying && visual != null && visual.isActiveAndEnabled;
        if (tree.IsDepleted && Application.isPlaying)
            DropLoot(animate ? tree.data.FallDuration : 0f);

        if (animate) visual.React(tree.data, tree.IsDepleted);
        else if (tree.IsDepleted) gameObject.SetActive(false);
    }

    private void DropLoot(float pickupDelay)
    {
        var data = tree.data;
        if (data.dropCount <= 0) return;
        var item = data.dropItem != null ? data.dropItem : InventoryCatalog.Instance?.treeDrop;
        if (item == null)
        {
            Debug.LogWarning($"Cây {name}: chưa cấu hình vật phẩm rơi.", this);
            return;
        }
        WorldItem.Spawn(item, data.dropCount, transform.position, gameObject.scene, pickupDelay);
    }
}
