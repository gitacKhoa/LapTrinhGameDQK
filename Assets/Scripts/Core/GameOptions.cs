using UnityEngine;

// Tùy chọn dùng chung giữa các nông trại, tách khỏi tiến độ trong bản lưu.
public static class GameOptions
{
    private const string VolumeKey = "Farm.Volume", FullscreenKey = "Farm.Fullscreen", AutoKey = "Farm.AutoSave";
    private const string MusicVolumeKey = "Farm.MusicVolume";
    private static float defaultVolume;
    private static bool defaultAutoSave;

    internal static void Initialize(float volume, bool autoSave)
    {
        defaultVolume = volume;
        defaultAutoSave = autoSave;
        Apply();
    }

    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, defaultVolume));
    public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.4f));
    public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
    public static bool AutoSave => PlayerPrefs.GetInt(AutoKey, defaultAutoSave ? 1 : 0) != 0;

    public static void Save(float volume, bool fullscreen, bool autoSave)
        => Save(volume, fullscreen, autoSave, MusicVolume);

    public static void Save(float volume, bool fullscreen, bool autoSave, float musicVolume)
    {
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(volume));
        PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(musicVolume));
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(AutoKey, autoSave ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }

    public static void Apply()
    {
        AudioListener.volume = Volume;
        if (!Application.isEditor && Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
    }
}
