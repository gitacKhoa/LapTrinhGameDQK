using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Movement Config", fileName = "MovementConfig")]
public sealed class MovementConfig : ScriptableObject
{
    [Min(0f)] public float moveSpeed = 4f;
    [Min(1f)] public float sprintMultiplier = 1.5f;

    public float Speed(bool sprinting) => sprinting ? moveSpeed * sprintMultiplier : moveSpeed;
}
