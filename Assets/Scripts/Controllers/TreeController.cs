using UnityEngine;

// Dữ liệu và trạng thái riêng của từng cây. TreeInteraction xử lý các lần bị chặt.
[DisallowMultipleComponent]
public class TreeController : MonoBehaviour
{
    public TreeData data;
    public int currentHealth;
    public int growthStage;
    public int InitialHealth { get; private set; }
    public bool IsDepleted => currentHealth <= 0;

    private void Awake()
    {
        if (currentHealth <= 0)
            currentHealth = data != null ? Mathf.Max(1, data.maxHealth) : 5;
        InitialHealth = currentHealth;
    }
}
