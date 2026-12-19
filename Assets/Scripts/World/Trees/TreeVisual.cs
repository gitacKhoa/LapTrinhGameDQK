using System.Collections;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(TreeController))]
public class TreeVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer trunk;
    private Quaternion restingRotation;

    private void Awake()
    {
        if (trunk == null)
        {
            Debug.LogError($"Cây {name}: thiếu SpriteRenderer thân cây.", this);
            enabled = false;
            return;
        }

        restingRotation = trunk.transform.localRotation;
        var tree = GetComponent<TreeController>();
        var stages = tree.data != null ? tree.data.growthSprites : null;
        if (stages == null || stages.Length == 0) return;
        var sprite = stages[Mathf.Clamp(tree.growthStage, 0, stages.Length - 1)];
        if (sprite != null) trunk.sprite = sprite;
    }

    internal void ResetPose()
    {
        StopAllCoroutines();
        if (trunk != null) trunk.transform.localRotation = restingRotation;
    }

    internal void React(TreeData data, bool falling)
    {
        ResetPose();
        StartCoroutine(Animate(data, falling));
    }

    private IEnumerator Animate(TreeData data, bool falling)
    {
        float duration = falling ? data.FallDuration : data.HitDuration;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float angle = falling ? data.FallAngle * t * t : data.HitAngle * Mathf.Sin(2 * Mathf.PI * t) * (1f - t);
            trunk.transform.localRotation = restingRotation * Quaternion.Euler(0, 0, angle);
            yield return null;
        }
        trunk.transform.localRotation = restingRotation;
        if (falling) gameObject.SetActive(false);
    }
}
