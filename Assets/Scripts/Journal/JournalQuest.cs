using UnityEngine;

public enum JournalLine { Farming, Interaction, Exploration, Husbandry }

// Mỗi trang là một Strategy chỉ đọc. Không lưu tiến độ hay đăng ký sự kiện trong ScriptableObject.
public abstract class JournalQuest : ScriptableObject
{
    [Tooltip("Mã duy nhất trong sổ. Không đổi mã khi đổi tên hoặc sắp xếp lại trang.")]
    public string saveId;
    public bool addedInExpansion;
    public string category;
    public string title;
    [TextArea(2, 6)] public string description;
    public string objective;
    [Min(1)] public int requiredCount;
    [SerializeField, Min(1)] private int goldReward = 50;
    public int GoldReward => goldReward;

    // Nhãn category có thể đổi trong Inspector mà không đổi tuyến hoặc điều kiện mở.
    public abstract JournalLine Line { get; }
    public abstract bool Matches(in JournalEvent signal);
}
