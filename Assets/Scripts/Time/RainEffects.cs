using Core;
using UnityEngine;

[RequireComponent(typeof(Camera)), DisallowMultipleComponent]
public sealed class RainEffects : MonoBehaviour
{
    [SerializeField] private Sprite drop;
    [SerializeField] private Material particleMaterial;
    [SerializeField, Min(1f)] private float dropsPerSecond = 220f;
    [SerializeField] private AudioClip ambience;
    [SerializeField, Range(0f, 1f)] private float volume = 0.16f;

    private WeatherManager weather;
    private ParticleSystem rain;
    private AudioSource audioLoop;

    private void OnEnable() => Bind();
    private void Start() => Bind();

    private void Bind()
    {
        if (weather != null || TimeManager.Instance == null) return;
        weather = TimeManager.Instance.Weather;
        weather.OnWeatherChanged += Apply;
        Apply(weather.Current);
    }

    private void OnDisable()
    {
        if (weather != null) weather.OnWeatherChanged -= Apply;
        weather = null;
        Apply(WeatherType.Sunny);
    }

    private void Apply(WeatherType type)
    {
        if (type != WeatherType.Rainy)
        {
            if (rain != null) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (audioLoop != null) audioLoop.Stop();
            return;
        }
        if (drop == null || particleMaterial == null || ambience == null)
        {
            Debug.LogError("RainEffects: thiếu sprite, vật liệu hoặc âm thanh mưa.", this);
            return;
        }
        if (rain == null) CreateRain();
        if (!rain.isPlaying) rain.Play();
        if (!audioLoop.isPlaying) audioLoop.Play();
    }

    private void CreateRain()
    {
        var cameraView = GetComponent<Camera>();
        float height = 2f * Mathf.Max(7f, cameraView.orthographicSize);
        float width = height * Mathf.Max(2.4f, cameraView.aspect);
        var obj = new GameObject("Rain");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, height * 0.5f, cameraView.nearClipPlane + 1f);
        rain = obj.AddComponent<ParticleSystem>();
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = rain.main;
        main.playOnAwake = false;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startSpeed = 0f;
        main.startLifetime = 1.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.58f);
        main.startColor = new Color(1f, 1f, 1f, 0.55f);
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width + 8f, 0.1f, 0.1f);
        var emission = rain.emission;
        emission.rateOverTime = dropsPerSecond;
        var velocity = rain.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = -3.5f;
        velocity.y = -height;
        velocity.z = 0f;
        var sheet = rain.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        sheet.AddSprite(drop);
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerName = "Weather";
        renderer.sharedMaterial = particleMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetTexture("_BaseMap", drop.texture);
        renderer.SetPropertyBlock(properties);

        audioLoop = obj.AddComponent<AudioSource>();
        audioLoop.playOnAwake = false;
        audioLoop.loop = true;
        audioLoop.clip = ambience;
        audioLoop.volume = volume;
        audioLoop.spatialBlend = 0f;
    }
}
