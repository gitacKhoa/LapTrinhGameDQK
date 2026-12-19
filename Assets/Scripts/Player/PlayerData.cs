
using System;
using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(-80)]
public class PlayerData : MonoBehaviour
{
    // ==========================================
    // 1. HEALTH
    // ==========================================

    [Header("Health")]

    [SerializeField, Min(1f)]
    private float maxHealth = 100f;

    [SerializeField, Min(0f)]
    private float currentHealth = 100f;


    // ==========================================
    // 2. STAMINA
    // ==========================================

    [Header("Stamina")]

    [SerializeField, Min(1f)]
    private float maxStamina = 100f;

    [SerializeField, Min(0f)]
    private float currentStamina = 100f;

    [SerializeField, Range(0f, 1f), Tooltip("Tỷ lệ thể lực còn lại để hiện cảnh báo mệt.")]
    private float tiredThreshold = 0.2f;


    // ==========================================
    // 3. EVENTS
    // ==========================================

    public event Action<float, float> HealthChanged;

    public event Action<float, float> StaminaChanged;

    public event Action Died;


    // ==========================================
    // 4. PUBLIC PROPERTIES
    // ==========================================

    public float MaxHealth => maxHealth;

    public float CurrentHealth => currentHealth;

    public float MaxStamina => maxStamina;

    public float CurrentStamina => currentStamina;

    public bool IsDead => currentHealth <= 0f;

    public bool IsExhausted => currentStamina <= 0f;
    public bool IsTired => !IsExhausted && currentStamina <= maxStamina * tiredThreshold;

    // Dữ liệu đã được kiểm tra trước khi nạp. Không phát Died hay mô phỏng nhận sát thương.
    internal void RestoreVitals(float health, float stamina)
    {
        currentHealth = health;
        currentStamina = stamina;
        HealthChanged?.Invoke(currentHealth, maxHealth);
        StaminaChanged?.Invoke(currentStamina, maxStamina);
    }


    // ==========================================
    // 5. INITIALIZATION
    // ==========================================

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        maxStamina = Mathf.Max(1f, maxStamina);

        currentHealth = Mathf.Clamp(
            currentHealth, 0f, maxHealth
        );

        currentStamina = Mathf.Clamp(
            currentStamina, 0f, maxStamina
        );
    }


    // ==========================================
    // 6. HEALTH MANAGEMENT
    // ==========================================

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        currentHealth = Mathf.Max(
            0f,
            currentHealth - amount
        );

        HealthChanged?.Invoke(currentHealth, maxHealth);

        if (IsDead)
            Died?.Invoke();
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        float previousHealth = currentHealth;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + amount
        );

        if (!Mathf.Approximately(previousHealth, currentHealth))
        {
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }


    // ==========================================
    // 7. STAMINA MANAGEMENT
    // ==========================================

    // Cho phép hoàn tất lần lao động cuối, kể cả khi chỉ còn một phần chi phí.
    internal void SpendWorkStamina(float cost)
    {
        TryConsumeStamina(Mathf.Min(currentStamina, cost));
    }

    public bool TryConsumeStamina(float amount)
    {
        if (!float.IsFinite(amount) || amount < 0f)
            return false;

        if (currentStamina < amount)
            return false;

        if (amount <= 0f)
            return true;

        currentStamina -= amount;

        StaminaChanged?.Invoke(currentStamina, maxStamina);

        return true;
    }

    public void RestoreStamina(float amount)
    {
        if (!float.IsFinite(amount) || amount <= 0f)
            return;

        float previousStamina = currentStamina;

        currentStamina = Mathf.Min(
            maxStamina,
            currentStamina + amount
        );

        if (!Mathf.Approximately(previousStamina, currentStamina))
        {
            StaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }
}
