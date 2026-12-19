using Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Light2D))]
public sealed class LanternLight : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float daytimeScale = 0.08f;
    [SerializeField, Range(0f, 0.15f)] private float flicker = 0.045f;
    [SerializeField, Min(0f)] private float flickerSpeed = 2.4f;
    private Light2D source;
    private float intensity, phase;

    private void Awake()
    {
        source = GetComponent<Light2D>();
        intensity = source.intensity;
        phase = Mathf.Repeat(transform.position.x * 0.37f + transform.position.y * 0.61f, 256f);
    }

    private void OnEnable() => Update();

    private void Update()
    {
        var clock = TimeManager.Instance;
        float hour = clock != null ? clock.TotalHours : 20f;
        float night = hour < 12f ? Mathf.InverseLerp(7f, 5f, hour) : Mathf.InverseLerp(17f, 20f, hour);
        float noise = Mathf.PerlinNoise(phase, Time.time * flickerSpeed) * 2f - 1f;
        source.intensity = intensity * Mathf.Lerp(daytimeScale, 1f, night) * (1f + noise * flicker);
    }
}
