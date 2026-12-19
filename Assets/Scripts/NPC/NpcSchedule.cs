using Core;
using UnityEngine;

// Chỉ gắn trên dân làng, không áp dụng cho vật nuôi dùng chung NPCWander.
[DisallowMultipleComponent]
public sealed class NpcSchedule : MonoBehaviour
{
    [SerializeField, Range(0, 23)] private int appearHour = TimeManager.DayStartHour;
    [SerializeField, Range(1, 24)] private int leaveHour = 20;
    private TimeManager clock;
    private bool hiddenBySchedule;

    private void OnValidate() => leaveHour = Mathf.Max(appearHour + 1, leaveHour);

    private void Start()
    {
        clock = TimeManager.Instance;
        if (clock == null) return;
        clock.OnHourChanged += Refresh;
        // Nếu TimeManager chưa Start, đợi mốc giờ đầu tiên thay vì coi giờ mặc định là nửa đêm.
        if (clock.Day > 0) Refresh(clock.Hour);
    }

    private void Refresh(int hour)
    {
        if (!enabled || (!hiddenBySchedule && !gameObject.activeInHierarchy)) return;
        bool night = hour < appearHour || hour >= leaveHour;
        if (night == hiddenBySchedule) return;
        hiddenBySchedule = night;
        gameObject.SetActive(!night);
    }

    // Khi GameObject đang ẩn, NPC vẫn phải nhận sự kiện đến giờ xuất hiện.
    private void OnDestroy()
    {
        if (clock != null) clock.OnHourChanged -= Refresh;
    }
}
