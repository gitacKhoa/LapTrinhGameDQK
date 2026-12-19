// Điều chỉnh màu và cường độ đèn Light2D theo giờ của TimeManager để tạo ánh sáng sáng sớm, giữa trưa, hoàng
// hôn và ban đêm.

using Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Light2D))]
public class DayNightLight : MonoBehaviour
{
    [Header("Giờ chuyển ánh sáng")]
    [SerializeField, Range(0, 19)] private int dawnHour = 5;
    [SerializeField, Range(1, 20)] private int morningHour = 6;
    [SerializeField, Range(2, 21)] private int noonHour = 12;
    [SerializeField, Range(3, 22)] private int eveningHour = 18;
    [SerializeField, Range(4, 23)] private int nightHour = 20;

    [Header("Color By Time")]
    [SerializeField] private Color morningColor = new Color(1f, 0.77f, 0.55f);
    [SerializeField] private Color noonColor = Color.white;
    [SerializeField] private Color eveningColor = new Color(1f, 0.48f, 0.20f);
    [SerializeField] private Color nightColor = new Color(0.09f, 0.13f, 0.23f);

    [Header("Intensity By Time")]
    [SerializeField, Min(0)] private float morningIntensity = 0.85f;
    [SerializeField, Min(0)] private float noonIntensity = 1.0f;
    [SerializeField, Min(0)] private float eveningIntensity = 0.75f;
    [SerializeField, Min(0)] private float nightIntensity = 0.35f;
    [SerializeField] private Color rainTint = new(0.78f, 0.87f, 1f);
    [SerializeField, Range(0f, 1f)] private float rainIntensity = 0.88f;

    private Light2D globalLight;
    private TimeManager clock;
    private Color tint = Color.white;
    private float brightness = 1f;

    private void OnValidate()
    {
        morningHour = Mathf.Max(dawnHour + 1, morningHour);
        noonHour = Mathf.Max(morningHour + 1, noonHour);
        eveningHour = Mathf.Max(noonHour + 1, eveningHour);
        nightHour = Mathf.Max(eveningHour + 1, nightHour);
    }

    private void Awake()
    {
        globalLight = GetComponent<Light2D>();
    }

    private void OnEnable() => BindClock();
    private void Start() => BindClock();

    private void BindClock()
    {
        if (clock != null || TimeManager.Instance == null) return;
        clock = TimeManager.Instance;
        clock.OnMinuteChanged += Refresh;
        clock.Weather.OnWeatherChanged += ApplyWeather;
        ApplyWeather(clock.Weather.Current);
    }

    private void OnDisable()
    {
        if (clock == null) return;
        clock.OnMinuteChanged -= Refresh;
        clock.Weather.OnWeatherChanged -= ApplyWeather;
        clock = null;
    }

    private void ApplyWeather(WeatherType weather)
    {
        tint = weather == WeatherType.Rainy ? rainTint : Color.white;
        brightness = weather == WeatherType.Rainy ? rainIntensity : 1f;
        Refresh(clock.Hour, clock.Minute);
    }

    private void Refresh(int hour, int minute)
    {
        EvaluateLighting(hour + minute / 60f, out Color targetColor, out float targetIntensity);
        globalLight.color = targetColor * tint;
        globalLight.intensity = targetIntensity * brightness;
    }

    private void EvaluateLighting(float hour, out Color col, out float intensity)
    {
        if (hour < morningHour)
        {
            float k = Mathf.InverseLerp(dawnHour, morningHour, hour);
            col = Color.Lerp(nightColor, morningColor, k);
            intensity = Mathf.Lerp(nightIntensity, morningIntensity, k);
        }
        else if (hour < noonHour)
        {
            float k = Mathf.InverseLerp(morningHour, noonHour, hour);
            col = Color.Lerp(morningColor, noonColor, k);
            intensity = Mathf.Lerp(morningIntensity, noonIntensity, k);
        }
        else if (hour < eveningHour)
        {
            float k = Mathf.InverseLerp(noonHour, eveningHour, hour);
            col = Color.Lerp(noonColor, eveningColor, k);
            intensity = Mathf.Lerp(noonIntensity, eveningIntensity, k);
        }
        else if (hour < nightHour)
        {
            float k = Mathf.InverseLerp(eveningHour, nightHour, hour);
            col = Color.Lerp(eveningColor, nightColor, k);
            intensity = Mathf.Lerp(eveningIntensity, nightIntensity, k);
        }
        else
        {
            col = nightColor;
            intensity = nightIntensity;
        }
    }
}
