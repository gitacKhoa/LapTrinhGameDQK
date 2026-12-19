using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class JournalArea : MonoBehaviour
{
    [SerializeField] private JournalTarget target;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || target == null) return;
        if (other.TryGetComponent<PlayerData>(out var vitals) && vitals.IsExhausted) return;
        // Chỉ nhận collider thân người, không đếm thêm TriggerZone của con khi đi qua biên.
        if (other.TryGetComponent<PlayerJournal>(out var journal) && journal.isActiveAndEnabled &&
            journal.gameObject.scene == gameObject.scene)
            journal.Events.Explore(target);
    }
}
