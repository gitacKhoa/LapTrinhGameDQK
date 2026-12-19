using UnityEngine;

// Bộ điều khiển phát ý định di chuyển; chỉ component này áp vận tốc lên thân vật lý.
[RequireComponent(typeof(PlayerController), typeof(Rigidbody2D)), DisallowMultipleComponent]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField] private MovementConfig config;
    private PlayerController input;
    private Rigidbody2D body;

    private void Awake()
    {
        input = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();
        if (config == null)
        {
            Debug.LogError("PlayerMovement: thiếu Movement Config.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        body.linearVelocity = input.isActiveAndEnabled && input.IsMoving
            ? input.MoveInput * (input.IsExhausted ? config.ExhaustedSpeed : config.Speed(input.IsSprinting))
            : Vector2.zero;
    }

    private void OnDisable()
    {
        if (body != null) body.linearVelocity = Vector2.zero;
    }
}
