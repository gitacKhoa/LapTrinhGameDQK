using UnityEngine;

// Thứ tự trong mảng là thứ tự lật trang, không phải điều kiện mở khóa.
[CreateAssetMenu(menuName = "Living Farm/Journal/Book")]
public sealed class JournalDefinition : ScriptableObject
{
    public string title;
    public string letterTitle;
    [TextArea(5, 12)] public string letter;
    public JournalQuest[] quests = System.Array.Empty<JournalQuest>();
}
