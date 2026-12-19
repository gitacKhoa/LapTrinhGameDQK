using System.Collections.Generic;
using UnityEngine;

// Clip, âm lượng và khoảng cách nghe được chỉnh ngay trên AudioSource của từng loài.
[DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
public sealed class AnimalVoice : MonoBehaviour
{
    [Header("Khoảng nghỉ giữa các tiếng kêu (giây)")]
    [SerializeField, Min(0.1f)] private float minInterval = 14f;
    [SerializeField, Min(0.1f)] private float maxInterval = 30f;
    [SerializeField] private bool respondToInteraction = true;
    [SerializeField, Min(0f)] private float responseCooldown = 3f;

    // Tách khỏi UnityEngine.Random để âm thanh không làm đổi kết quả gieo hạt, rơi đồ.
    private static readonly System.Random Random = new();
    private static readonly List<AnimalVoice> Voices = new();
    private AudioSource source;
    private float nextCall;
    private float nextResponse;

    private void OnValidate() => maxInterval = Mathf.Max(minInterval, maxInterval);

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source.clip != null) return;
        Debug.LogWarning("AnimalVoice: chưa gán tiếng kêu vào AudioSource.", this);
        enabled = false;
    }

    private void OnEnable()
    {
        Voices.Add(this);
        // Rải đều lần đầu kể cả khi mọi con trong chuồng có cùng khoảng nghỉ.
        nextCall = Time.time + (float)Random.NextDouble() * minInterval;
    }

    private void OnDisable()
    {
        Voices.Remove(this);
        if (source != null) source.Stop();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || AudioListener.pause)
        {
            if (source.isPlaying) source.Stop();
            return;
        }
        if (Time.time >= nextCall) TryCall();
    }

    internal void Respond()
    {
        if (respondToInteraction && isActiveAndEnabled && Time.timeScale > 0f &&
            !AudioListener.pause && Time.time >= nextResponse) TryCall();
    }

    private void TryCall()
    {
        nextCall = Time.time + Mathf.Lerp(minInterval, maxInterval, (float)Random.NextDouble());
        if (!source.isActiveAndEnabled || source.isPlaying || source.clip == null) return;

        // Chỉ kiểm tra lúc đến lượt kêu. Một đàn ở xa không làm đàn khác im lặng.
        foreach (var other in Voices)
        {
            if (other == this || other.gameObject.scene != gameObject.scene || !other.source.isPlaying) continue;
            float radius = Mathf.Max(source.maxDistance, other.source.maxDistance);
            if ((other.transform.position - transform.position).sqrMagnitude < radius * radius) return;
        }
        source.Play();
        nextResponse = Time.time + responseCooldown;
    }
}
