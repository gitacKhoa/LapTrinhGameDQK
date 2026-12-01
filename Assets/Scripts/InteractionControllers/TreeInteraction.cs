using UnityEngine;

public class TreeInteraction :MonoBehaviour , IDestroyable
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public bool CanInteract(PlayerController player)
    {
        return true;
    }

    public void Interact(PlayerController player)
    {
        Debug.Log("Mở rương!");

        // Mở giao diện Inventory của rương.
    }

    public bool CanDestroy(PlayerController player)
    {
        return true;
    }

    // Thực hiện tương tác.
    public void Destroy(PlayerController player)
    {
        Debug.Log("Đốn cây!");
        // Thực hiện logic đốn cây, ví dụ: giảm HP của cây, tạo hiệu ứng, v.v.
    }
    // Update is called once per frame
    void Update()
    {

    }
}
