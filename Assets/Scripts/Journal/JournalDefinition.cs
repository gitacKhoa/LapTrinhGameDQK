using UnityEngine;

// Mỗi tuyến mở lần lượt theo thứ tự trang, độc lập với các tuyến còn lại.
[CreateAssetMenu(menuName = "Living Farm/Journal/Book")]
public sealed class JournalDefinition : ScriptableObject
{
    public string title;
    public string letterTitle;
    [TextArea(5, 12)] public string letter;
    [Tooltip("Trong cùng một tuyến, hoàn thành trang trước để mở trang sau.")]
    public JournalQuest[] quests = System.Array.Empty<JournalQuest>();
}
