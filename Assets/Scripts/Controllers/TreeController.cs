// Quản lý máu của từng cây gỗ: khởi tạo máu, trừ máu khi bị chặt và tắt cây khi hết máu.

using UnityEngine;

public class TreeController : MonoBehaviour
{
    public TreeData data;
    public int currentHealth;
    public int growthStage;

    void Awake()
    {
        if (currentHealth <= 0)
            currentHealth = data != null ? Mathf.Max(1, data.maxHealth) : 5;
    }

    public void Chop()
    {
        if (currentHealth <= 0) return;
        if (--currentHealth == 0)
        {
            var drop = data != null && data.dropItem != null ? data.dropItem : PlayerInventory.FindItem("wood");
            var amount = data != null ? Mathf.Max(1, data.dropAmount) : 1;
            PlayerInventory.Add(drop, amount);
            gameObject.SetActive(false);
        }
    }
}
