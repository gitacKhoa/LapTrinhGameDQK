// Quản lý máu của từng cây gỗ: khởi tạo máu, trừ máu khi bị chặt và tắt cây khi hết máu.

using UnityEngine;

[DisallowMultipleComponent]
public class TreeController : MonoBehaviour
{
    public TreeData data;
    public int currentHealth;
    public int growthStage;

    public bool IsDepleted => currentHealth <= 0;

    void Awake()
    {
        if (currentHealth <= 0)
            currentHealth = data != null ? Mathf.Max(1, data.maxHealth) : 5;
    }

    public bool Chop()
    {
        if (!isActiveAndEnabled || IsDepleted) return false;
        currentHealth--;
        if (IsDepleted)
            gameObject.SetActive(false);
        return true;
    }
}
