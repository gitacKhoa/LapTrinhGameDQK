using UnityEngine;

[DisallowMultipleComponent]
public class BushController : MonoBehaviour, IDestroyable, ISavedResource
{
    [SerializeField] private Animator animator;
    [SerializeField] private BushData data;
    private const float PickupDelay = 0.2f;
    private bool cleared;

    public bool CanTakeHit => this != null && isActiveAndEnabled && !cleared;
    int ISavedResource.InitialHealth => 1;
    int ISavedResource.Health => cleared ? 0 : 1;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (data == null) Debug.LogWarning("Bụi chưa được gán BushData, sẽ không rơi hạt.", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (animator == null || !other.CompareTag("Player"))
            return;

        animator.SetTrigger("bush");
    }

    public void ApplyHit(int damage = 1)
    {
        if (damage <= 0 || !CanTakeHit) return;
        cleared = true;
        if (Application.isPlaying && data != null)
        {
            var seed = data.RollSeed();
            if (seed != null) WorldItem.Spawn(seed, 1, transform.position, gameObject.scene, PickupDelay);
        }
        gameObject.SetActive(false);
    }

    // Vật phẩm rơi được lưu riêng; không quay thưởng lần nữa khi nạp.
    void ISavedResource.RestoreHealth(int health)
    {
        cleared = health == 0;
        gameObject.SetActive(!cleared);
    }
}
