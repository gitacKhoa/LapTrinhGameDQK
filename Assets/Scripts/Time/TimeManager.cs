// Điều khiển đồng hồ trong game, tốc độ trôi thời gian, tạm dừng và chuyển ngày. Phát sự kiện khi phút, giờ
// hoặc ngày thay đổi.

using System;
using UnityEngine;

namespace Core
{
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }
        public const int DayStartHour = 6;
        private const float MinimumMinuteDuration = 0.01f;

        [Header("Time Settings")]
        [Tooltip("Số giây thực để đồng hồ trong game chạy một phút.")]
        [SerializeField, Min(MinimumMinuteDuration)] private float realSecondsPerGameMinute = 10f;
        [Tooltip("Giờ thức dậy sau khi ngủ hoặc tự chuyển ngày.")]
        [SerializeField, Range(0, 23)] private int wakeHour = DayStartHour;
        [SerializeField, Range(0, 23), Tooltip("Giờ tự chuyển ngày, 0 là nửa đêm.")]
        private int dayEndHour;

        [Header("Start Time")]
        [SerializeField, Min(1)] private int startDay = 1;
        [SerializeField, Range(0, 23)] private int startHour = DayStartHour;
        [SerializeField, Range(0, 59)] private int startMinute = 0;

        [SerializeField] private WeatherManager weather = new();
        public WeatherManager Weather => weather;

        public int WakeHour => wakeHour;
        public int Day { get; private set; }
        public int Hour { get; private set; }
        public int Minute { get; private set; }

        /// <summary>Giá trị thời gian liên tục (ví dụ 6.5 = 6:30, 18.0 = 18:00) để nội suy mượt mà.</summary>
        public float TotalHours => Hour + (Minute / 60f);

        /// <summary>Cờ tạm dừng thời gian (dùng khi mở menu hoặc tạm dừng game).</summary>
        public bool IsPaused { get; set; }

        public event Action<int, int> OnMinuteChanged; // (hour, minute)
        public event Action<int> OnHourChanged;       // (hour)
        public event Action<int> OnDayStarted;        // (day)
        public event Action<int> OnDayEnded;          // (day)

        private float minuteTimer;
        public float MinuteProgress => minuteTimer / realSecondsPerGameMinute;

        private void OnValidate()
        {
            realSecondsPerGameMinute = Mathf.Max(MinimumMinuteDuration, realSecondsPerGameMinute);
            startDay = Mathf.Clamp(startDay, 1, int.MaxValue - 1);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            RestoreTime(startDay, startHour, startMinute, 0f);
        }

        // Khôi phục thời điểm, không kết thúc ngày hiện tại hay cho cây lớn thêm.
        internal void RestoreTime(int day, int hour, int minute, float progress, WeatherType savedWeather = WeatherType.Sunny)
        {
            Day = day;
            Hour = hour;
            Minute = minute;
            minuteTimer = progress * realSecondsPerGameMinute;

            weather.Apply(savedWeather);
            OnDayStarted?.Invoke(Day);
            OnHourChanged?.Invoke(Hour);
            OnMinuteChanged?.Invoke(Hour, Minute);
        }

        private void Update()
        {
            if (IsPaused) return;

            minuteTimer += Time.deltaTime;
            while (minuteTimer >= realSecondsPerGameMinute)
            {
                minuteTimer -= realSecondsPerGameMinute;
                AdvanceOneMinute();
            }
        }

        private void AdvanceOneMinute()
        {
            Minute++;
            if (Minute >= 60)
            {
                Minute = 0;
                Hour = (Hour + 1) % 24;
                if (Hour == dayEndHour)
                {
                    EndDay();
                    return;
                }

                OnHourChanged?.Invoke(Hour);
            }

            OnMinuteChanged?.Invoke(Hour, Minute);
        }

#if UNITY_EDITOR
        [ContextMenu("Sang ngày mới (Play Mode)")]
        private void PreviewNextDay()
        {
            if (Application.isPlaying && Instance == this) EndDay();
        }
#endif

        /// <summary>Kết thúc ngày hiện tại và bắt đầu ngày mới vào giờ thức dậy.</summary>
        public void EndDay()
        {
            OnDayEnded?.Invoke(Day);

            Day++;
            Hour = WakeHour;
            Minute = 0;
            minuteTimer = 0f;

            weather.RollDay();
            OnDayStarted?.Invoke(Day);
            OnHourChanged?.Invoke(Hour);
            OnMinuteChanged?.Invoke(Hour, Minute);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
        }

        public string GetFormattedTime() => $"{Hour:00}:{Minute:00}";
        public string GetFormattedDay() => $"Day {Day}";
    }
}
