using UnityEngine;


public interface IInteractable
{
    // Kiểm tra đối tượng có thể tương tác hay không.
    bool CanInteract(PlayerController player);

    // Thực hiện tương tác.
    void Interact(PlayerController player);
}
