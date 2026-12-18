using Core;
using UnityEngine;

// Chỉ gắn trên dân làng, không áp dụng cho vật nuôi dùng chung NPCWander.
[DisallowMultipleComponent]
public sealed class NpcSchedule : MonoBehaviour
{
    private const int Night = 20;
    private TimeManager clock;
    private bool hiddenBySchedule;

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
        bool night = hour < TimeManager.DayStartHour || hour >= Night;
        if (night == hiddenBySchedule) return;
        hiddenBySchedule = night;
        gameObject.SetActive(!night);
    }

    // Vẫn phải nhận sự kiện lúc 06:00 khi GameObject đang ẩn.
    private void OnDestroy()
    {
        if (clock != null) clock.OnHourChanged -= Refresh;
    }
}
