using UnityEngine;

// Dùng chính tham chiếu asset làm định danh. Đổi tên NPC hay GameObject không làm hỏng nhiệm vụ.
[CreateAssetMenu(menuName = "Living Farm/Journal/Target")]
public sealed class JournalTarget : ScriptableObject
{
    public string displayName;
}
