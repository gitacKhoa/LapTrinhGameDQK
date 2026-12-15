using System.Collections;
using UnityEngine;

// Only the tree reacts here. Player animation, selected tool and input live in PickaxeHandler.
[DisallowMultipleComponent]
[RequireComponent(typeof(TreeController))]
public sealed class TreeInteraction : MonoBehaviour, IDestroyable
{
    [SerializeField] private Transform trunk;
    private TreeController tree;
    private Quaternion restingRotation;
    private const float FallTime = 0.38f;

    public bool CanTakeHit => this != null && isActiveAndEnabled && tree != null &&
        tree.isActiveAndEnabled && !tree.IsDepleted;

    private void Awake()
    {
        tree = GetComponent<TreeController>();
        if (trunk == null) trunk = transform.Find("Trunk") ?? transform.Find("Tree");
        if (trunk != null) restingRotation = trunk.localRotation;
    }

    public void ApplyHit()
    {
        // A second impact can arrive after the node has been depleted or removed.
        if (!CanTakeHit) return;
        tree.currentHealth--;
        if (tree.IsDepleted && Application.isPlaying) DropLoot();

        if (Application.isPlaying && trunk != null)
        {
            StopAllCoroutines();
            StartCoroutine(React(tree.IsDepleted));
        }
        else if (tree.IsDepleted) gameObject.SetActive(false);
    }

    private IEnumerator React(bool falling)
    {
        float duration = falling ? FallTime : 0.22f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float angle = falling ? -85f * t * t : 3f * Mathf.Sin(2 * Mathf.PI * t) * (1f - t);
            trunk.localRotation = restingRotation * Quaternion.Euler(0, 0, angle);
            yield return null;
        }
        trunk.localRotation = restingRotation;
        if (falling) gameObject.SetActive(false);
    }

    private void DropLoot()
    {
        var data = tree.data;
        int count = data != null ? data.dropCount : TreeData.DefaultDropCount;
        if (count <= 0) return;
        var item = data != null ? data.dropItem : null;
        if (item == null) item = InventoryCatalog.Instance?.GetItem("wood");
        if (item != null) WorldItem.Spawn(item, count, transform.position, gameObject.scene, FallTime);
    }
}
