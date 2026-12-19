using System;
using Core;
using UnityEngine;

// Chỉ chứa dữ liệu của phiên chơi. Tham chiếu asset được phân giải lại từ catalog khi nạp.
[Serializable]
public sealed class GameSnapshot
{
    public const int CurrentVersion = 1;
    public const int NameLimit = 24;

    public int version;
    public string scene, playerName, farmName;
    public Vector3 position;
    public Vector2 facing;
    public float health, stamina;
    public int day, hour, minute;
    public float minuteProgress;
    public WeatherType weather;
    public PlayerSnapshot player;
    public FarmSnapshot farm;

    public static bool ValidName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > NameLimit) return false;
        foreach (char c in value)
            if (char.IsControl(c) || c == '<' || c == '>') return false;
        return true;
    }

    public bool ValidHeader(string sceneName, float maxHealth, float maxStamina) =>
        version == CurrentVersion && scene == sceneName && ValidName(playerName) && ValidName(farmName) &&
        float.IsFinite(position.sqrMagnitude) && Mathf.Approximately(facing.sqrMagnitude, 1f) &&
        health >= 0 && health <= maxHealth && stamina >= 0 && stamina <= maxStamina &&
        day > 0 && day < int.MaxValue && hour >= 0 && hour < 24 && minute >= 0 && minute < 60 &&
        minuteProgress >= 0 && minuteProgress < 1 && (weather == WeatherType.Sunny || weather == WeatherType.Rainy) &&
        player != null && farm != null;
}
