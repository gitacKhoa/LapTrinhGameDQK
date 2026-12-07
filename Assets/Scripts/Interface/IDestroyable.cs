using UnityEngine;

public interface IDestroyable
{
    // Kiểm tra đối tượng có thể tương tác hay không.
    public bool CanDestroy(PlayerController player);

    // Thực hiện tương tác.
    public void Destroy(PlayerController player);
}
