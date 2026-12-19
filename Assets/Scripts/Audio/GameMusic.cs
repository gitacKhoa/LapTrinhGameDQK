using UnityEngine;

// Nhạc chạy độc lập với thời gian game và Timeline khi chờ người chơi đọc thoại.
[DisallowMultipleComponent, DefaultExecutionOrder(-65)]
public sealed class GameMusic : MonoBehaviour
{
    [SerializeField] private AudioClip farmMusic;
    [SerializeField] private AudioClip endingMusic;
    [SerializeField, Min(0.1f)] private float fadeSeconds = 1.6f;

    private AudioSource farm, ending, current;
    private float farmWeight, endingWeight, volume;

    private void Awake()
    {
        if (farmMusic == null || endingMusic == null)
        {
            Debug.LogError("GameMusic: cần gán nhạc nông trại và nhạc kết.", this);
            enabled = false;
            return;
        }
        farm = CreateTrack(farmMusic);
        ending = CreateTrack(endingMusic);
    }

    private AudioSource CreateTrack(AudioClip clip)
    {
        var source = PlayerAudio.CreateChannel(clip.name, transform);
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
        return source;
    }

    private void OnEnable() => SetVolume(GameOptions.MusicVolume);

    internal void Play(bool isEnding) => current = isEnding ? ending : farm;

    internal void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        if (farm != null) farm.volume = volume * Mathf.Sqrt(farmWeight);
        if (ending != null) ending.volume = volume * Mathf.Sqrt(endingWeight);
    }

    private void Update()
    {
        if (current == null) return;
        float step = Time.unscaledDeltaTime / fadeSeconds;
        Fade(farm, ref farmWeight, step);
        Fade(ending, ref endingWeight, step);
    }

    private void Fade(AudioSource source, ref float weight, float step)
    {
        float target = source == current ? 1f : 0f;
        if (weight == target) return;
        if (weight == 0f) source.Play();
        weight = Mathf.MoveTowards(weight, target, step);
        source.volume = volume * Mathf.Sqrt(weight);
        if (weight == 0f) source.Stop();
    }

    private void OnDisable()
    {
        if (farm != null) farm.Stop();
        if (ending != null) ending.Stop();
        farmWeight = endingWeight = 0f;
    }
}
