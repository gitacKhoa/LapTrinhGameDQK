
using System;
using UnityEngine;

[DisallowMultipleComponent]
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

    [SerializeField, Min(0f)]
    private float maxStamina = 100f;

    [SerializeField, Min(0f)]
    private float currentStamina = 100f;


    // ==========================================
    // 3. WALLET
    // ==========================================

    [Header("Wallet")]

    [SerializeField, Min(0)]
    private int money = 500;


    // ==========================================
    // 4. EVENTS
    // ==========================================

    public event Action<float, float> HealthChanged;

    public event Action<float, float> StaminaChanged;

    public event Action<int> MoneyChanged;

    public event Action Died;


    // ==========================================
    // 5. PUBLIC PROPERTIES
    // ==========================================

    public float MaxHealth => maxHealth;

    public float CurrentHealth => currentHealth;

    public float MaxStamina => maxStamina;

    public float CurrentStamina => currentStamina;

    public int Money => money;

    public bool IsDead => currentHealth <= 0f;


    // ==========================================
    // 6. INITIALIZATION
    // ==========================================

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        maxStamina = Mathf.Max(0f, maxStamina);

        currentHealth = Mathf.Clamp(
            currentHealth, 0f, maxHealth
        );

        currentStamina = Mathf.Clamp(
            currentStamina, 0f, maxStamina
        );

        money = Mathf.Max(0, money);
    }


    // ==========================================
    // 7. HEALTH MANAGEMENT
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
    // 8. STAMINA MANAGEMENT
    // ==========================================

    public bool TryConsumeStamina(float amount)
    {
        if (amount < 0f)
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
        if (amount <= 0f)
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


    // ==========================================
    // 9. MONEY MANAGEMENT
    // ==========================================

    public void AddMoney(int amount)
    {
        if (amount <= 0)
            return;

        money = (int)Mathf.Min(
            int.MaxValue,
            (long)money + amount
        );

        MoneyChanged?.Invoke(money);
    }

    public bool TrySpendMoney(int amount)
    {
        if (amount <= 0 || money < amount)
            return false;

        money -= amount;

        MoneyChanged?.Invoke(money);

        return true;
    }
}
