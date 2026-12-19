using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Movement Config", fileName = "MovementConfig")]
public sealed class MovementConfig : ScriptableObject
{
    [Min(0f)] public float moveSpeed = 4f;
    [Min(1f)] public float sprintMultiplier = 1.5f;
    [SerializeField, Range(0.05f, 0.5f), Tooltip("Tỷ lệ tốc độ đi bộ khi hết thể lực. Không thể chạy nhanh.")]
    private float exhaustedSpeedMultiplier = 0.2f;

    public float ExhaustedSpeed => moveSpeed * exhaustedSpeedMultiplier;

    public float Speed(bool sprinting) => sprinting ? moveSpeed * sprintMultiplier : moveSpeed;
}
