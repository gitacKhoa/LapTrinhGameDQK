using UnityEngine;

[DisallowMultipleComponent]
public class TreeController : MonoBehaviour
{
    public TreeData data;
    [Min(0)] public int growthStage;

    // Máu hiện tại thuộc từng cây, không ghi lại vào prefab hay TreeData.
    public int currentHealth { get; private set; }
    public int InitialHealth { get; private set; }
    public bool IsDepleted => currentHealth <= 0;

    private void Awake()
    {
        if (data == null || data.maxHealth <= 0)
        {
            Debug.LogError($"Cây {name}: cần gán TreeData có Max Health lớn hơn 0.", this);
            enabled = false;
            return;
        }

        InitialHealth = currentHealth = data.maxHealth;
    }

    internal void TakeDamage(int amount)
    {
        if (amount > 0) currentHealth = Mathf.Max(0, currentHealth - amount);
    }

    internal void RestoreHealth(int health) => currentHealth = Mathf.Clamp(health, 0, InitialHealth);
}
