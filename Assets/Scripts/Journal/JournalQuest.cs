using UnityEngine;

// Mỗi trang là một Strategy chỉ đọc. Không lưu tiến độ hay đăng ký sự kiện trong ScriptableObject.
public abstract class JournalQuest : ScriptableObject
{
    [Tooltip("Mã duy nhất trong sổ. Không đổi mã khi đổi tên hoặc sắp xếp lại trang.")]
    public string saveId;
    public string category;
    public string title;
    [TextArea(2, 6)] public string description;
    public string objective;
    [Min(1)] public int requiredCount;

    public abstract bool Matches(in JournalEvent signal);
}
