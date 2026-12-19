using UnityEngine;

[DisallowMultipleComponent]
public class BushController : MonoBehaviour, IDestroyable, ISavedResource
{
    [SerializeField] private Animator animator;
    [SerializeField] private BushData data;
    [SerializeField] private string rustleTrigger = "bush";
    private int damageTaken;

    private int MaxHealth => data != null ? data.MaxHealth : BushData.DefaultMaxHealth;
    private int Health => Mathf.Max(0, MaxHealth - damageTaken);
    public bool CanTakeHit => this != null && isActiveAndEnabled && Health > 0;
    int ISavedResource.InitialHealth => MaxHealth;
    int ISavedResource.Health => Health;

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

        animator.SetTrigger(rustleTrigger);
    }

    public void ApplyHit(int damage)
    {
        if (damage <= 0 || !CanTakeHit) return;
        damageTaken += Mathf.Min(damage, Health);
        if (Health > 0) return;
        if (Application.isPlaying && data != null)
        {
            var seed = data.RollSeed();
            if (seed != null) WorldItem.Spawn(seed, data.DropCount, transform.position, gameObject.scene, data.PickupDelay);
        }
        gameObject.SetActive(false);
    }

    // Vật phẩm rơi được lưu riêng; không quay thưởng lần nữa khi nạp.
    void ISavedResource.RestoreHealth(int health)
    {
        damageTaken = MaxHealth - health;
        gameObject.SetActive(health > 0);
    }
}
